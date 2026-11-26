using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Búsqueda y entrega: una ráfaga de viento esparce cuatro documentos alrededor del habitante.
    /// El usuario los encuentra (brillan en el suelo), los lee, toma el que tiene la respuesta
    /// correcta y se lo entrega. De vez en cuando el viento vuelve a mover los documentos.
    /// Incluye una breve presentación con narración y una animación de entrega.
    /// </summary>
    public class SearchDynamic : WorldDynamic
    {
        [SerializeField] private Sprite itemSprite;
        [SerializeField] private float spawnMin = 4f;
        [SerializeField] private float spawnMax = 8f;
        [SerializeField] private float pickDistance = 1.2f;
        [SerializeField] private float deliverDistance = 1.9f;

        [Header("Viento")]
        [SerializeField] private float gustIntervalMin = 9f;
        [SerializeField] private float gustIntervalMax = 13f;

        private static readonly Color[] Tints =
        {
            Color.white, new Color(1f, 0.8f, 0.8f), new Color(0.8f, 0.9f, 1f), new Color(0.85f, 1f, 0.8f)
        };
        private static readonly Color GlowUnread = new Color(1f, 0.9f, 0.45f, 0.55f);
        private static readonly Color GlowRead = new Color(0.55f, 0.9f, 0.6f, 0.45f);

        private class Item
        {
            public GameObject root;
            public Transform visual;
            public SpriteRenderer paper;
            public SpriteRenderer glow;
            public Vector2 home;
            public bool read;
            public bool moving;
        }

        private readonly List<Item> items = new List<Item>();
        private readonly List<GameObject> temps = new List<GameObject>();
        private SpriteRenderer carriedIcon;
        private int carried = -1;
        private bool introPlaying;
        private bool delivering;
        private float gustTimer;
        private string lastIntroReto;
        private Transform giverBody;
        private Vector3 giverBodyPos;

        public override string Id => "busqueda";
        public override bool HoldsTimer => introPlaying || delivering;

        private string Npc => Ctx != null && !string.IsNullOrEmpty(Ctx.reto.personaje) ? Ctx.reto.personaje : "el habitante";

        public override string Instructions(ChallengeData reto)
        {
            string npc = string.IsNullOrEmpty(reto.personaje) ? "el habitante" : reto.personaje;
            return "Justo cuando ibas a resolver el reto, ocurrió algo inesperado… ¡Mantente atento! " +
                   $"Cuando puedas moverte, busca los documentos (brillan en el suelo), pulsa E para leerlos y entrégale a {npc} el que tenga la respuesta correcta.";
        }

        public override string Hint(ChallengeData reto) => "Busca los documentos que brillan y pulsa E para leerlos";

        private static bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;

        // ------------------------------------------------------------------ Creación

        protected override void Spawn()
        {
            carried = -1;
            delivering = false;
            gustTimer = Random.Range(gustIntervalMin, gustIntervalMax);
            var used = new List<Vector2> { Center };
            if (player != null) used.Add(player.position);
            for (int i = 0; i < Ctx.options.Length; i++)
            {
                WorldSpawner.TryFindPoint(Center, spawnMin, spawnMax, used, 2.2f, out var p);
                used.Add(p);
                items.Add(CreateItem(i, p));
            }

            if (player != null)
            {
                var icon = new GameObject("DocumentoLlevado");
                icon.transform.SetParent(player, false);
                icon.transform.localPosition = new Vector3(0.45f, 0.85f, 0);
                icon.transform.localScale = Vector3.one * 0.6f;
                carriedIcon = icon.AddComponent<SpriteRenderer>();
                carriedIcon.sprite = itemSprite;
                carriedIcon.sortingLayerName = "UI";
                carriedIcon.sortingOrder = 50;
                icon.SetActive(false);
            }

            // Cuerpo del habitante (para que dé un saltito al recibir el documento)
            giverBody = null;
            if (Ctx.giver != null)
            {
                Transform body = Ctx.giver.Find("Body");
                if (body == null)
                {
                    var sr = Ctx.giver.GetComponentInChildren<SpriteRenderer>();
                    if (sr != null && sr.transform != Ctx.giver) body = sr.transform;
                }
                if (body != null) { giverBody = body; giverBodyPos = body.localPosition; }
            }
        }

        private Item CreateItem(int index, Vector2 position)
        {
            var root = new GameObject($"Documento {Letter(index)}");
            root.transform.position = position;

            // Brillo en el suelo para encontrarlo con facilidad
            var glowGo = new GameObject("Brillo");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            var glow = glowGo.AddComponent<SpriteRenderer>();
            glow.sprite = CircleSprite();
            glow.color = GlowUnread;
            glow.sortingLayerName = "Player";
            glow.sortingOrder = -29990;

            var visual = new GameObject("Papel");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * 0.8f;
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = itemSprite;
            sr.color = Tints[index % Tints.Length];
            sr.sortingLayerName = "Player";
            visual.AddComponent<YSorting>();

            return new Item { root = root, visual = visual.transform, paper = sr, glow = glow, home = position };
        }

        protected override void OnBegin()
        {
            base.OnBegin(); // crea los documentos en sus lugares
            StartCoroutine(Intro());
        }

        protected override void Despawn()
        {
            StopAllCoroutines();
            introPlaying = false;
            delivering = false;
            foreach (var it in items) if (it.root != null) Destroy(it.root);
            items.Clear();
            foreach (var t in temps) if (t != null) Destroy(t);
            temps.Clear();
            if (carriedIcon != null) Destroy(carriedIcon.gameObject);
            carriedIcon = null;
            carried = -1;
            if (giverBody != null) giverBody.localPosition = giverBodyPos;
            giverBody = null;
        }

        // ------------------------------------------------------------------ Juego

        private void Update()
        {
            if (!IsRunning || player == null) return;
            AnimateItems();

            if (introPlaying || delivering) return;

            // Ráfagas de viento que mueven los documentos
            if (Playing)
            {
                gustTimer -= Time.deltaTime;
                if (gustTimer <= 0f)
                {
                    gustTimer = Random.Range(gustIntervalMin, gustIntervalMax);
                    StartCoroutine(Gust());
                }
            }

            // Entrega al habitante
            if (carried >= 0 && Ctx.giver != null && Vector2.Distance(player.position, Ctx.giver.position) < deliverDistance)
            {
                ShowIndicator(Ctx.giver);
                if (InteractPressed)
                {
                    int i = carried;
                    OpenPrompt($"Entregar a {Npc}", $"¿Entregar el documento que dice?\n\n{Ctx.options[i]}",
                        "Entregar", "Todavía no", () => StartCoroutine(Deliver(i)), null);
                }
                return;
            }

            // Documento más cercano
            int nearest = -1;
            float best = pickDistance;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.root == null || !it.root.activeSelf || it.moving) continue;
                float d = Vector2.Distance(player.position, it.root.transform.position);
                if (d < best) { best = d; nearest = i; }
            }

            ShowIndicator(nearest >= 0 ? items[nearest].root.transform : null);

            if (nearest >= 0 && InteractPressed)
            {
                int i = nearest;
                MarkRead(i);
                OpenPrompt($"Documento {Letter(i)}", $"El documento dice:\n\n{Ctx.options[i]}",
                    "Tomar", "Dejar", () => { Take(i); GameManager.Instance.EnterDynamic(); }, UpdateHint);
            }
        }

        /// <summary>Los documentos se agitan como papeles al viento y su brillo late.</summary>
        private void AnimateItems()
        {
            float t = Time.time;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.root == null || !it.root.activeSelf) continue;
                if (!it.moving)
                {
                    it.visual.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(t * 2.4f + i) * 0.06f, 0f);
                    it.visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3.1f + i * 1.7f) * 7f);
                }
                float pulse = 0.85f + Mathf.Sin(t * 3f + i) * 0.15f;
                it.glow.transform.localScale = new Vector3(1.25f, 0.6f, 1f) * pulse;
                var c = it.read ? GlowRead : GlowUnread;
                c.a *= 0.7f + Mathf.Sin(t * 3f + i) * 0.3f;
                it.glow.color = c;
            }
            if (carriedIcon != null && carriedIcon.gameObject.activeSelf)
                carriedIcon.transform.localPosition = new Vector3(0.45f, 0.85f + Mathf.Sin(t * 4f) * 0.05f, 0f);
        }

        private void MarkRead(int i)
        {
            if (i < 0 || i >= items.Count || items[i].read) return;
            items[i].read = true;
            // Los documentos ya leídos se ven un poco más apagados
            var c = items[i].paper.color;
            items[i].paper.color = Color.Lerp(c, new Color(0.75f, 0.75f, 0.75f), 0.35f);
        }

        private int ReadCount()
        {
            int n = 0;
            foreach (var it in items) if (it.read) n++;
            return n;
        }

        private void UpdateHint()
        {
            if (hud == null || !IsRunning) return;
            if (carried >= 0) hud.SetHint($"Llevas el documento {Letter(carried)}: entrégaselo a {Npc} (E) o cámbialo por otro");
            else if (ReadCount() >= items.Count) hud.SetHint($"Ya leíste todos: toma el correcto y llévaselo a {Npc}");
            else hud.SetHint($"Documentos leídos: {ReadCount()} de {items.Count}. Busca los que brillan y pulsa E");
        }

        private void Take(int i)
        {
            // El documento que llevaba vuelve a su lugar
            if (carried >= 0 && carried < items.Count && items[carried].root != null)
            {
                var prev = items[carried];
                prev.root.SetActive(true);
                StartCoroutine(Fly(prev, player.position + Vector3.up * 0.8f, prev.home, 0.45f, 1.2f));
            }

            carried = i;
            var it = items[i];
            // El documento salta a las manos del personaje
            StartCoroutine(PickUp(it));
            UpdateHint();
        }

        private IEnumerator PickUp(Item it)
        {
            it.moving = true;
            Vector2 from = it.root.transform.position;
            yield return Tween(0.25f, k =>
            {
                if (it.root == null || player == null) return;
                Vector2 to = (Vector2)player.position + new Vector2(0.45f, 0.85f);
                it.root.transform.position = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                it.visual.localScale = Vector3.one * Mathf.Lerp(0.8f, 0.6f, k);
            });
            if (it.root != null)
            {
                it.root.SetActive(false);
                it.visual.localScale = Vector3.one * 0.8f;
                it.root.transform.position = it.home;
                it.moving = false;
            }
            if (carriedIcon != null && carried >= 0)
            {
                carriedIcon.color = Tints[carried % Tints.Length];
                carriedIcon.gameObject.SetActive(true);
            }
        }

        /// <summary>Vuelo con arco y giro de un documento (al caer o al moverlo el viento).</summary>
        private IEnumerator Fly(Item it, Vector2 from, Vector2 to, float duration, float height)
        {
            it.moving = true;
            float spin = Random.Range(-540f, 540f);
            yield return Tween(duration, k =>
            {
                if (it.root == null) return;
                it.root.transform.position = Vector2.Lerp(from, to, 1f - (1f - k) * (1f - k));
                it.visual.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(k * Mathf.PI) * height, 0f);
                it.visual.localRotation = Quaternion.Euler(0, 0, spin * (1f - k));
            });
            if (it.root != null)
            {
                it.root.transform.position = to;
                it.home = to;
                Puff(to + Vector2.down * 0.2f, 3, 0.35f);
            }
            it.moving = false;
        }

        // ------------------------------------------------------------------ Viento

        private IEnumerator Gust()
        {
            Wind(0.9f, Random.value < 0.5f ? 1f : -1f);
            var used = new List<Vector2> { Center };
            if (player != null) used.Add(player.position);
            foreach (var it in items) if (it.root != null) used.Add(it.home);

            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.root == null || !it.root.activeSelf || it.moving || i == carried) continue;
                if (!WorldSpawner.TryFindPoint(it.home, 0.8f, 1.8f, used, 1.6f, out var p)) continue;
                if (Vector2.Distance(p, Center) > spawnMax + 1f || Vector2.Distance(p, Center) < spawnMin * 0.6f) continue;
                used.Add(p);
                StartCoroutine(Fly(it, it.home, p, 0.7f, 0.5f));
            }
            if (hud != null && Playing)
            {
                hud.SetHint("¡Una ráfaga de viento movió los documentos!");
                yield return Wait(1.6f);
                UpdateHint();
            }
        }

        /// <summary>Líneas de viento que cruzan alrededor del habitante.</summary>
        private void Wind(float duration, float dir)
        {
            for (int i = 0; i < 9; i++)
            {
                var go = new GameObject("Viento");
                temps.Add(go);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = CircleSprite();
                sr.color = new Color(1f, 1f, 1f, 0f);
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 32000;
                Vector2 start = Center + new Vector2(-dir * Random.Range(5f, 8f), Random.Range(-4f, 4f));
                Vector2 end = start + new Vector2(dir * Random.Range(9f, 13f), Random.Range(-0.6f, 0.6f));
                float length = Random.Range(0.9f, 1.8f);
                StartCoroutine(WindStreak(go, sr, start, end, length, duration * Random.Range(0.8f, 1.2f), Random.Range(0f, 0.35f)));
            }
        }

        private IEnumerator WindStreak(GameObject go, SpriteRenderer sr, Vector2 start, Vector2 end, float length, float duration, float delay)
        {
            yield return Wait(delay);
            go.transform.localScale = new Vector3(length, 0.06f, 1f);
            yield return Tween(duration, k =>
            {
                if (go == null) return;
                go.transform.position = Vector2.Lerp(start, end, k) + Vector2.up * Mathf.Sin(k * Mathf.PI * 2f) * 0.15f;
                sr.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.7f);
            });
            temps.Remove(go);
            if (go != null) Destroy(go);
        }

        // ------------------------------------------------------------------ Presentación

        private IEnumerator Intro()
        {
            introPlaying = true;
            bool repeat = lastIntroReto == Ctx.reto.id;
            lastIntroReto = Ctx.reto.id;
            GameManager.Instance.EnterChallenge(); // el personaje se queda quieto mientras mira
            if (hud != null) hud.SetHint(repeat ? "¡Otra vez el viento!" : "…");

            foreach (var it in items) it.root.SetActive(false);

            if (!repeat) yield return Narrate("antes");

            // Ráfaga: los documentos salen volando desde el mostrador
            AudioManager.Instance.Play(Sfx.Click);
            Wind(1.3f, 1f);
            yield return Wait(0.3f);
            if (hud != null) hud.SetHint("¡El viento se llevó los documentos!");
            Vector2 from = Center + Vector2.up * 0.5f;
            int landed = 0;
            foreach (var it in items)
            {
                it.root.SetActive(true);
                it.root.transform.position = from;
                var item = it;
                StartCoroutine(FlyCount(item, from, it.home, () => landed++));
                yield return Wait(0.15f);
            }
            while (landed < items.Count) yield return null;
            yield return Wait(0.3f);

            if (!repeat) yield return Narrate("despues");

            introPlaying = false;
            UpdateHint();
            while (GameManager.Instance != null && GameManager.Instance.IsPaused) yield return null;
            if (IsRunning) GameManager.Instance.EnterDynamic();
        }

        private IEnumerator FlyCount(Item it, Vector2 from, Vector2 to, System.Action done)
        {
            float d = Vector2.Distance(from, to);
            yield return Fly(it, from, to, Mathf.Clamp(d * 0.13f, 0.6f, 1.1f), 1.4f + d * 0.08f);
            done();
        }

        /// <summary>
        /// Narración breve: StreamingAssets/Contenido/Dialogos/&lt;reto&gt;_dinamica_&lt;parte&gt;.txt (si existe).
        /// </summary>
        private IEnumerator Narrate(string part)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || dm.IsRunning || Ctx.reto == null) yield break;
            string file = $"{Ctx.reto.id.ToLowerInvariant()}_dinamica_{part}.txt";
            if (!System.IO.File.Exists(System.IO.Path.Combine(ContentRepository.DialoguesRoot, file))) yield break;

            bool done = false;
            System.Action finish = () =>
            {
                done = true;
                if (IsRunning && GameManager.Instance != null) GameManager.Instance.EnterChallenge();
            };
            dm.PlayFile(file, finish, finish);
            while (!done && IsRunning) yield return null;
        }

        // ------------------------------------------------------------------ Entrega

        private IEnumerator Deliver(int i)
        {
            if (delivering || !IsRunning) yield break;
            delivering = true;
            if (hud != null) hud.SetHint($"Entregando el documento a {Npc}…");
            if (carriedIcon != null) carriedIcon.gameObject.SetActive(false);

            // El documento vuela de las manos del personaje al habitante
            var go = new GameObject("Entrega");
            temps.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = itemSprite;
            sr.color = Tints[i % Tints.Length];
            sr.sortingLayerName = "UI";
            sr.sortingOrder = 60;
            go.transform.localScale = Vector3.one * 0.6f;
            Vector2 from = (Vector2)player.position + new Vector2(0.45f, 0.85f);
            Vector2 to = Ctx.giver != null ? (Vector2)Ctx.giver.position + Vector2.up * 0.6f : from;
            yield return Tween(0.45f, k =>
            {
                go.transform.position = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
                go.transform.rotation = Quaternion.Euler(0, 0, 360f * k);
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 0.35f, k);
            });
            temps.Remove(go);
            Destroy(go);
            Puff(to, 6, 0.5f);
            AudioManager.Instance.Play(Sfx.Click);

            // El habitante lo revisa: dos saltitos
            if (giverBody != null)
            {
                for (int k = 0; k < 2; k++)
                    yield return Tween(0.22f, t => giverBody.localPosition = giverBodyPos + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f);
                giverBody.localPosition = giverBodyPos;
            }
            yield return Wait(0.35f);

            delivering = false;
            Pick(i);
        }

        // ------------------------------------------------------------------ Efectos y utilidades

        private void Puff(Vector2 at, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Polvo");
                temps.Add(go);
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = CircleSprite();
                sr.color = new Color(1f, 0.98f, 0.92f, 0.9f);
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 32000;
                Vector2 dir = Random.insideUnitCircle.normalized;
                StartCoroutine(PuffRoutine(go, sr, at, at + dir * spread * Random.Range(0.6f, 1f), Random.Range(0.08f, 0.15f)));
            }
        }

        private IEnumerator PuffRoutine(GameObject go, SpriteRenderer sr, Vector2 from, Vector2 to, float size)
        {
            yield return Tween(0.45f, k =>
            {
                if (go == null) return;
                go.transform.position = Vector2.Lerp(from, to, 1f - (1f - k) * (1f - k));
                go.transform.localScale = Vector3.one * size * Mathf.Lerp(1f, 2.2f, k);
                var c = sr.color; c.a = 0.9f * (1f - k); sr.color = c;
            });
            temps.Remove(go);
            if (go != null) Destroy(go);
        }

        private IEnumerator Tween(float duration, System.Action<float> step)
        {
            float t = 0f;
            while (t < duration)
            {
                if (!Paused) t += Time.deltaTime;
                step(Mathf.Clamp01(t / duration));
                yield return null;
            }
            step(1f);
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!Paused) t += Time.deltaTime;
                yield return null;
            }
        }

        private static Sprite circle;

        /// <summary>Círculo suave generado en tiempo de ejecución (brillo, polvo y viento).</summary>
        private static Sprite CircleSprite()
        {
            if (circle != null) return circle;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01((1f - d) * 3f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circle;
        }
    }
}

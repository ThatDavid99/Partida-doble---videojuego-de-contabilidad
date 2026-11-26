using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Recolección («El huerto contable»): el habitante sembró un huerto donde cada tipo de fruta
    /// representa una respuesta. Las frutas brotan del suelo en una breve presentación; el usuario
    /// recoge (pasando por encima) las tres del tipo correcto y se las lleva al habitante.
    /// </summary>
    public class RecoleccionDynamic : WorldDynamic
    {
        [SerializeField] private DynamicLegendView legend;
        [SerializeField] private Sprite[] itemSprites = new Sprite[4];
        [SerializeField] private string[] itemNames = { "manzanas", "naranjas", "uvas", "arándanos" };
        [SerializeField] private int perType = 3;
        [SerializeField] private float spawnMin = 2.5f;
        [SerializeField] private float spawnMax = 8.5f;
        [SerializeField] private float collectDistance = 0.75f;
        [SerializeField] private float itemScale = 0.9f;

        private static readonly Color Leaf = new Color(0.45f, 0.75f, 0.35f, 0.95f);
        private static readonly Color Sparkle = new Color(1f, 0.95f, 0.55f, 0.95f);

        private class Item
        {
            public GameObject go;
            public Transform visual;
            public int type;
            public bool busy;
        }

        private readonly List<Item> items = new List<Item>();
        private readonly List<GameObject> temps = new List<GameObject>();
        private int[] counts;
        private bool asking;
        private bool introPlaying;
        private bool delivering;
        private string lastIntroReto;
        private Transform giverBody;
        private Vector3 giverBodyPos;

        public override string Id => "recoleccion";
        public override bool HoldsTimer => introPlaying || delivering;

        public override string Instructions(ChallengeData reto)
        {
            string npc = string.IsNullOrEmpty(reto.personaje) ? "el habitante" : reto.personaje;
            return $"{npc} sembró un huerto contable: cada tipo de fruta representa una respuesta (mira la lista de la izquierda). " +
                   $"Pasa por encima de las frutas para recogerlas y completa las {perType} del tipo de la respuesta correcta.";
        }

        public override string Hint(ChallengeData reto) => $"Recoge las {perType} frutas de la respuesta correcta";

        private string Name(int type) => itemNames != null && type < itemNames.Length ? itemNames[type] : $"tipo {type + 1}";

        private static bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;

        // ------------------------------------------------------------ Creación

        protected override void Spawn()
        {
            asking = false;
            delivering = false;
            int n = Mathf.Min(Ctx.options.Length, itemSprites.Length);
            counts = new int[n];
            var used = new List<Vector2> { Center };
            if (player != null) used.Add(player.position);
            for (int t = 0; t < n; t++) SpawnType(t, used, false);

            if (legend != null)
            {
                var sprites = new Sprite[n];
                var colors = new Color[n];
                for (int i = 0; i < n; i++) { sprites[i] = itemSprites[i]; colors[i] = Color.white; }
                legend.ShowLegend("Frutas y respuestas", Ctx.options, sprites, colors);
                for (int i = 0; i < n; i++) UpdateCounter(i);
            }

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

        private void SpawnType(int type, List<Vector2> used, bool sprout)
        {
            for (int k = 0; k < perType; k++)
            {
                WorldSpawner.TryFindPoint(Center, spawnMin, spawnMax, used, 1.3f, out var p);
                used.Add(p);
                var go = new GameObject($"Fruta {Name(type)}");
                go.transform.position = p;

                // Sombra en el suelo
                var shadowGo = new GameObject("Sombra");
                shadowGo.transform.SetParent(go.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, -0.3f, 0f);
                shadowGo.transform.localScale = new Vector3(0.55f, 0.2f, 1f);
                var shadow = shadowGo.AddComponent<SpriteRenderer>();
                shadow.sprite = DynamicFx.Circle();
                shadow.color = new Color(0.1f, 0.15f, 0.05f, 0.25f);
                shadow.sortingLayerName = "Player";
                shadow.sortingOrder = -29990;

                var visual = new GameObject("Fruta");
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = Vector3.one * itemScale;
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = itemSprites[type];
                sr.sortingLayerName = "Player";
                visual.AddComponent<YSorting>();

                var item = new Item { go = go, visual = visual.transform, type = type };
                items.Add(item);
                if (sprout) StartCoroutine(Sprout(item, k * 0.12f));
            }
        }

        protected override void OnBegin()
        {
            base.OnBegin(); // crea las frutas en sus lugares
            StartCoroutine(Intro());
        }

        protected override void Despawn()
        {
            StopAllCoroutines();
            foreach (var it in items) if (it.go != null) Destroy(it.go);
            items.Clear();
            foreach (var t in temps) if (t != null) Destroy(t);
            temps.Clear();
            if (legend != null) legend.Hide();
            if (giverBody != null) giverBody.localPosition = giverBodyPos;
            giverBody = null;
            asking = introPlaying = delivering = false;
        }

        private void UpdateCounter(int type)
        {
            if (legend == null) return;
            string s = "";
            for (int k = 0; k < perType; k++) s += k < counts[type] ? "●" : "○";
            legend.SetCounter(type, s);
        }

        // ------------------------------------------------------------ Presentación

        private IEnumerator Intro()
        {
            introPlaying = true;
            bool repeat = lastIntroReto == Ctx.reto.id;
            lastIntroReto = Ctx.reto.id;
            GameManager.Instance.EnterChallenge(); // el personaje se queda quieto mientras mira
            if (hud != null) hud.SetHint(repeat ? "El huerto vuelve a dar frutos…" : "…");
            foreach (var it in items) it.go.SetActive(false);

            if (!repeat) yield return Narrate("antes");

            // ¡Las frutas brotan del suelo!
            if (hud != null) hud.SetHint("¡El huerto está brotando!");
            int done = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                StartCoroutine(SproutCount(item, () => done++));
                if (i % 3 == 0) AudioManager.Instance.Play(Sfx.Click);
                yield return DynamicFx.Wait(repeat ? 0.04f : 0.09f);
            }
            while (done < items.Count) yield return null;
            yield return DynamicFx.Wait(0.3f);

            if (!repeat) yield return Narrate("despues");

            introPlaying = false;
            if (hud != null) hud.SetHint(Hint(Ctx.reto));
            while (GameManager.Instance != null && GameManager.Instance.IsPaused) yield return null;
            if (IsRunning) GameManager.Instance.EnterDynamic();
        }

        private IEnumerator SproutCount(Item item, System.Action done)
        {
            yield return Sprout(item, 0f);
            done();
        }

        /// <summary>Hojitas que salen del suelo y la fruta que crece con un rebote.</summary>
        private IEnumerator Sprout(Item item, float delay)
        {
            if (delay > 0f) yield return DynamicFx.Wait(delay);
            if (item.go == null) yield break;
            item.busy = true;
            item.go.SetActive(true);
            item.visual.localScale = Vector3.zero;
            Burst(item.go.transform.position + Vector3.down * 0.2f, 6, Leaf, 1.6f, 0.12f);
            yield return DynamicFx.Tween(0.4f, k =>
            {
                if (item.visual == null) return;
                float s = Mathf.LerpUnclamped(0f, itemScale, DynamicFx.EaseOutBack(k));
                item.visual.localScale = new Vector3(s, s, 1f);
            });
            item.busy = false;
        }

        /// <summary>Narración: StreamingAssets/Contenido/Dialogos/&lt;reto&gt;_dinamica_&lt;parte&gt;.txt (si existe).</summary>
        private IEnumerator Narrate(string part)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || dm.IsRunning || Ctx.reto == null) yield break;
            string file = $"{Ctx.reto.id.ToLowerInvariant()}_dinamica_{part}.txt";
            if (!PanelNarrator.Exists(file)) yield break;
            bool finished = false;
            System.Action finish = () =>
            {
                finished = true;
                if (IsRunning && GameManager.Instance != null) GameManager.Instance.EnterChallenge();
            };
            dm.PlayFile(file, finish, finish);
            while (!finished && IsRunning) yield return null;
        }

        // ------------------------------------------------------------ Juego

        private void Update()
        {
            if (!IsRunning) return;

            // Las frutas se mecen suavemente
            float time = Time.time;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.go == null || !it.go.activeSelf || it.busy) continue;
                it.visual.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(time * 2.2f + i)) * 0.08f, 0f);
                it.visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.7f + i * 0.9f) * 6f);
            }

            if (!Playing || player == null || asking || introPlaying || delivering) return;

            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                if (it.go == null) { items.RemoveAt(i); continue; }
                if (it.busy || !it.go.activeSelf) continue;
                if (Vector2.Distance(player.position, it.go.transform.position) > collectDistance) continue;

                items.RemoveAt(i);
                counts[it.type]++;
                AudioManager.Instance.Play(Sfx.Click);
                UpdateCounter(it.type);
                StartCoroutine(Collect(it));
                if (counts[it.type] >= perType)
                {
                    Ask(it.type);
                    return;
                }
            }
        }

        /// <summary>La fruta salta hacia el personaje y desaparece con un destello.</summary>
        private IEnumerator Collect(Item it)
        {
            it.busy = true;
            temps.Add(it.go);
            Vector2 from = it.go.transform.position;
            yield return DynamicFx.Tween(0.25f, k =>
            {
                if (it.go == null || player == null) return;
                Vector2 to = (Vector2)player.position + Vector2.up * 0.9f;
                it.go.transform.position = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.7f;
                float s = Mathf.Lerp(itemScale, itemScale * 0.4f, k);
                it.visual.localScale = new Vector3(s, s, 1f);
            });
            if (it.go != null)
            {
                Burst(it.go.transform.position, 6, Sparkle, 1.4f, 0.1f);
                temps.Remove(it.go);
                Destroy(it.go);
            }
        }

        private void Ask(int type)
        {
            asking = true;
            OpenPrompt($"¡Completaste las {Name(type)}!",
                $"Las {Name(type)} corresponden a la respuesta:\n\n{Ctx.options[type]}",
                "Es la correcta", "Seguir buscando",
                () => StartCoroutine(Deliver(type)),
                () =>
                {
                    // Cambió de opinión: esas frutas vuelven a brotar en otros lugares.
                    asking = false;
                    if (!IsRunning) return;
                    counts[type] = 0;
                    var used = new List<Vector2>();
                    foreach (var it in items) if (it.go != null) used.Add(it.go.transform.position);
                    if (player != null) used.Add(player.position);
                    SpawnType(type, used, true);
                    UpdateCounter(type);
                });
        }

        // ------------------------------------------------------------ Entrega

        private IEnumerator Deliver(int type)
        {
            if (delivering || !IsRunning) yield break;
            delivering = true;
            if (hud != null) hud.SetHint($"Llevando las {Name(type)}…");
            Vector2 to = Ctx.giver != null ? (Vector2)Ctx.giver.position + Vector2.up * 0.6f
                       : player != null ? (Vector2)player.position : Vector2.zero;

            // Las tres frutas vuelan del personaje al habitante, una tras otra
            int landed = 0;
            for (int k = 0; k < perType; k++)
            {
                StartCoroutine(Throw(type, to, () => landed++));
                yield return DynamicFx.Wait(0.15f);
            }
            while (landed < perType) yield return null;
            Burst(to, 10, Sparkle, 1.8f, 0.12f);
            AudioManager.Instance.Play(Sfx.Click);

            // El habitante celebra con dos saltitos
            if (giverBody != null)
            {
                for (int k = 0; k < 2; k++)
                    yield return DynamicFx.Tween(0.22f, t => giverBody.localPosition = giverBodyPos + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f);
                giverBody.localPosition = giverBodyPos;
            }
            yield return DynamicFx.Wait(0.3f);
            delivering = false;
            Pick(type);
        }

        private IEnumerator Throw(int type, Vector2 to, System.Action done)
        {
            var go = new GameObject("FrutaEntregada");
            temps.Add(go);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = itemSprites[type];
            sr.sortingLayerName = "UI";
            sr.sortingOrder = 60;
            Vector2 from = player != null ? (Vector2)player.position + Vector2.up * 0.9f : to;
            yield return DynamicFx.Tween(0.45f, k =>
            {
                if (go == null) return;
                go.transform.position = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.1f;
                go.transform.localScale = Vector3.one * Mathf.Lerp(itemScale * 0.6f, itemScale * 0.35f, k);
                go.transform.rotation = Quaternion.Euler(0, 0, 300f * k);
            });
            temps.Remove(go);
            if (go != null) Destroy(go);
            done();
        }

        // ------------------------------------------------------------ Partículas en el mundo

        private void Burst(Vector2 at, int count, Color color, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Particula");
                temps.Add(go);
                go.transform.position = at;
                go.transform.localScale = Vector3.one * size * Random.Range(0.7f, 1.3f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = DynamicFx.Circle();
                sr.color = color;
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 32000;
                Vector2 v = Random.insideUnitCircle.normalized * speed * Random.Range(0.5f, 1f) + Vector2.up * speed * 0.5f;
                StartCoroutine(ParticleRoutine(go, sr, v, Random.Range(0.45f, 0.7f)));
            }
        }

        private IEnumerator ParticleRoutine(GameObject go, SpriteRenderer sr, Vector2 v, float life)
        {
            float t = 0f;
            Color c0 = sr.color;
            while (t < life && go != null)
            {
                float dt = Paused ? 0f : Time.deltaTime;
                t += dt;
                v += Vector2.down * 4f * dt;
                go.transform.position += (Vector3)(v * dt);
                var c = c0;
                c.a = c0.a * Mathf.Clamp01(1f - t / life);
                sr.color = c;
                yield return null;
            }
            temps.Remove(go);
            if (go != null) Destroy(go);
        }
    }
}

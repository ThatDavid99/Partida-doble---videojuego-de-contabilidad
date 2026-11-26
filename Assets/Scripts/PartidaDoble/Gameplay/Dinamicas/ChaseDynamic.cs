using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Persecución: cuatro pollos huyen por la isla, cada uno con una de las opciones.
    /// El usuario los alcanza, consulta qué respuesta lleva cada uno y atrapa al correcto.
    /// </summary>
    public class ChaseDynamic : WorldDynamic
    {
        [SerializeField] private RuntimeAnimatorController runnerController;
        [SerializeField] private Sprite runnerSprite;
        [SerializeField] private float spawnMin = 3f;
        [SerializeField] private float spawnMax = 6.5f;
        [SerializeField] private float wanderRadius = 7f;
        [SerializeField] private float catchDistance = 1.3f;

        [Header("Presentación: los pollos salen de un cofre")]
        [SerializeField] private Sprite[] chestFrames = new Sprite[0]; // cerrado → abierto
        [SerializeField] private Sprite puffSprite;
        [SerializeField] private float chestScale = 1.1f;

        private static readonly Color[] Tints =
        {
            Color.white, new Color(1f, 0.72f, 0.78f), new Color(1f, 0.93f, 0.5f), new Color(0.68f, 1f, 0.68f)
        };
        private static readonly string[] TintNames = { "azul", "rosado", "amarillo", "verde" };

        private readonly List<ChaseRunner> runners = new List<ChaseRunner>();
        private readonly List<GameObject> effects = new List<GameObject>();
        private bool introPlaying;
        private bool outroPlaying;
        private string lastIntroReto;

        public override bool HoldsTimer => introPlaying || outroPlaying;

        public override string Id => "persecucion";

        public override string Instructions(ChallengeData reto) =>
            // No se adelanta lo que va a pasar: la presentación (cofre y pollos) lo cuenta después.
            "Justo cuando ibas a resolver el reto, surgió una situación inesperada… ¡Mantente atento a lo que pasa! " +
            "Cuando puedas moverte, acércate y pulsa E para ver qué respuesta lleva cada uno, y quédate solo con la correcta.";

        public override string Hint(ChallengeData reto) => "Atrapa al pollo que tenga la respuesta correcta (E)";

        protected override void Spawn()
        {
            var used = new List<Vector2>();
            if (player != null) used.Add(player.position);
            for (int i = 0; i < Ctx.options.Length; i++)
            {
                WorldSpawner.TryFindPoint(Center, spawnMin, spawnMax, used, 1.6f, out var p);
                used.Add(p);
                runners.Add(CreateRunner(i, p));
            }
        }

        private ChaseRunner CreateRunner(int index, Vector2 position)
        {
            var go = new GameObject($"Pollo {TintNames[index % TintNames.Length]}");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 1.25f; // un poco más grandes para verlos bien
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = runnerSprite;
            sr.color = Tints[index % Tints.Length];
            sr.sortingLayerName = "Player";
            go.AddComponent<YSorting>();

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.mass = 0.2f;
            rb.linearDamping = 4f;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.22f;
            col.offset = new Vector2(0, -0.15f);

            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = runnerController;

            var runner = go.AddComponent<ChaseRunner>();
            runner.Setup(index, Center, wanderRadius, player);
            return runner;
        }

        protected override void Despawn()
        {
            StopAllCoroutines();
            if (introPlaying || outroPlaying) Cinematic.End();
            introPlaying = false;
            outroPlaying = false;
            foreach (var r in runners) if (r != null) Destroy(r.gameObject);
            runners.Clear();
            foreach (var e in effects) if (e != null) Destroy(e);
            effects.Clear();
        }

        protected override void OnBegin()
        {
            base.OnBegin(); // crea los pollos en sus puntos de destino
            if (chestFrames != null && chestFrames.Length > 0 && runners.Count > 0)
                StartCoroutine(Intro());
        }

        // ------------------------------------------------------------------
        //  Presentación: un cofre aparece, se sacude, se abre y los pollos salen saltando.
        // ------------------------------------------------------------------

        private IEnumerator Intro()
        {
            introPlaying = true;
            bool repeat = lastIntroReto == Ctx.reto.id; // al reintentar, versión corta
            lastIntroReto = Ctx.reto.id;
            GameManager.Instance.EnterChallenge(); // el personaje se queda quieto mientras mira
            if (hud != null) hud.SetHint(repeat ? "¡Otra vez se escapan!" : "¿Qué hay en ese cofre?…");

            var targets = new List<Vector2>();
            foreach (var r in runners)
            {
                targets.Add(r.transform.position);
                r.Scripted = true;
                r.gameObject.SetActive(false);
            }

            // Lugar del cofre: cerca del habitante, sin tapar al personaje.
            Vector2 chestPos = FindChestPoint();
            Cinematic.Begin(chestPos); // los habitantes se quedan quietos y la cámara enfoca el cofre

            var chest = new GameObject("CofreDePollos");
            effects.Add(chest);
            chest.transform.position = chestPos;
            var sr = chest.AddComponent<SpriteRenderer>();
            sr.sprite = chestFrames[0];
            sr.sortingLayerName = "Player";
            chest.AddComponent<YSorting>();

            // Aparece con un pequeño rebote
            yield return Animate(0.35f, k =>
            {
                float s = k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
                chest.transform.localScale = Vector3.one * chestScale * s;
            });
            Puff(chestPos, 5, 0.5f);

            if (!repeat)
            {
                yield return Wait(0.25f);
                // Un primer temblor llama la atención…
                AudioManager.Instance.Play(Sfx.Click);
                yield return Animate(0.25f, t => chest.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 4f) * 5f * (1f - t)));
                chest.transform.rotation = Quaternion.identity;
                // …y el habitante cuenta qué hay dentro (archivo Dialogos/<reto>_dinamica_antes.txt).
                yield return Narrate("antes");
                yield return Wait(0.2f);
                // Se sacude cada vez más fuerte
                for (int k = 0; k < 3; k++)
                {
                    AudioManager.Instance.Play(Sfx.Click);
                    float strength = 6f + k * 5f;
                    yield return Animate(0.32f, t =>
                    {
                        chest.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 6f) * strength * (1f - t));
                        chest.transform.position = chestPos + Vector2.up * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.08f * (k + 1);
                    });
                    chest.transform.rotation = Quaternion.identity;
                    chest.transform.position = chestPos;
                    yield return Wait(0.18f);
                }
            }

            // Se abre
            if (hud != null) hud.SetHint("¡Los pollos se escaparon con las respuestas!");
            for (int f = 1; f < chestFrames.Length; f++)
            {
                if (chestFrames[f] != null) sr.sprite = chestFrames[f];
                yield return Wait(0.06f);
            }
            Vector2 mouth = chestPos + Vector2.up * 0.5f;
            Puff(mouth, 8, 0.9f);

            // Los pollos salen saltando, uno tras otro, hacia sus lugares
            int landed = 0;
            for (int i = 0; i < runners.Count; i++)
            {
                StartCoroutine(JumpOut(runners[i], mouth, targets[i], () => landed++));
                yield return Wait(0.16f);
            }
            while (landed < runners.Count) yield return null;
            yield return Wait(0.35f);
            // El habitante explica qué pasó (archivo Dialogos/<reto>_dinamica_despues.txt).
            if (!repeat) yield return Narrate("despues");

            // El cofre se cierra y desaparece
            sr.sprite = chestFrames[0];
            yield return Animate(0.3f, k => chest.transform.localScale = Vector3.one * chestScale * (1f - k));
            Puff(chestPos, 5, 0.5f);
            effects.Remove(chest);
            Destroy(chest);

            if (hud != null) hud.SetHint(Hint(Ctx.reto));
            Cinematic.End();
            introPlaying = false;
            while (GameManager.Instance != null && GameManager.Instance.IsPaused) yield return null;
            if (IsRunning) GameManager.Instance.EnterDynamic();
        }

        // ------------------------------------------------------------------
        //  Cierre: tras atrapar un pollo, todos vuelven corriendo al cofre y este desaparece.
        // ------------------------------------------------------------------

        private IEnumerator Outro(int caught)
        {
            if (outroPlaying || !IsRunning) yield break;
            if (chestFrames == null || chestFrames.Length == 0) { Pick(caught); yield break; }
            outroPlaying = true;
            Cinematic.Begin(player != null ? (Vector2)player.position : Center); // habitantes quietos desde ya
            if (hud != null) hud.SetHint("¡Atrapado! Los pollos vuelven a su cofre…");

            // El pollo atrapado da un saltito de alegría.
            ChaseRunner caughtRunner = runners.Find(r => r != null && r.Index == caught);
            foreach (var r in runners)
            {
                if (r == null) continue;
                r.Scripted = true;
                var body = r.GetComponent<Rigidbody2D>();
                if (body != null) { body.linearVelocity = Vector2.zero; body.simulated = false; }
                r.Animate(Vector2.zero);
            }
            if (caughtRunner != null)
            {
                Vector2 p0 = caughtRunner.transform.position;
                yield return Animate(0.35f, k => { if (caughtRunner != null) caughtRunner.transform.position = p0 + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.5f; });
            }

            // Aparece el cofre (cerca del habitante) y se abre.
            Vector2 chestPos = FindChestPoint();
            Cinematic.Begin(chestPos);
            var chest = new GameObject("CofreDePollos");
            effects.Add(chest);
            chest.transform.position = chestPos;
            var sr = chest.AddComponent<SpriteRenderer>();
            sr.sprite = chestFrames[0];
            sr.sortingLayerName = "Player";
            chest.AddComponent<YSorting>();
            yield return Animate(0.3f, k =>
            {
                float s = k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
                chest.transform.localScale = Vector3.one * chestScale * s;
            });
            Puff(chestPos, 5, 0.5f);
            for (int f = 1; f < chestFrames.Length; f++)
            {
                if (chestFrames[f] != null) sr.sprite = chestFrames[f];
                yield return Wait(0.05f);
            }

            // Todos corren hacia el cofre y saltan dentro; el atrapado entra al final.
            Vector2 mouth = chestPos + Vector2.up * 0.45f;
            var order = new List<ChaseRunner>();
            foreach (var r in runners) if (r != null && r != caughtRunner) order.Add(r);
            if (caughtRunner != null) order.Add(caughtRunner);
            int inside = 0;
            for (int i = 0; i < order.Count; i++)
            {
                StartCoroutine(RunInto(order[i], chestPos, mouth, () => inside++));
                yield return Wait(0.12f);
            }
            while (inside < order.Count) yield return null;

            // Se cierra, se sacude una vez y desaparece.
            for (int f = chestFrames.Length - 2; f >= 0; f--)
            {
                if (chestFrames[f] != null) sr.sprite = chestFrames[f];
                yield return Wait(0.05f);
            }
            AudioManager.Instance.Play(Sfx.Click);
            yield return Animate(0.3f, t => chest.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 4f) * 8f * (1f - t)));
            chest.transform.rotation = Quaternion.identity;
            yield return Wait(0.15f);
            yield return Animate(0.3f, k => chest.transform.localScale = Vector3.one * chestScale * (1f - k));
            Puff(chestPos, 7, 0.6f);
            yield return Wait(0.35f);

            outroPlaying = false;
            Cinematic.End();
            Pick(caught);
        }

        private IEnumerator RunInto(ChaseRunner runner, Vector2 chestPos, Vector2 mouth, System.Action onInside)
        {
            if (runner == null) { onInside(); yield break; }
            Vector2 from = runner.transform.position;
            // Corre hasta el pie del cofre…
            Vector2 stop = chestPos + (from - chestPos).normalized * 0.7f;
            float runTime = Mathf.Clamp(Vector2.Distance(from, stop) / 6f, 0.25f, 1.2f);
            runner.Animate(stop - from);
            yield return Animate(runTime, k => { if (runner != null) runner.transform.position = Vector2.Lerp(from, stop, k); });
            if (runner == null) { onInside(); yield break; }

            // …y salta adentro haciéndose pequeño.
            Vector3 fullScale = runner.transform.localScale;
            runner.Animate(mouth - stop);
            yield return Animate(0.35f, k =>
            {
                if (runner == null) return;
                runner.transform.position = Vector2.Lerp(stop, mouth, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.7f;
                runner.transform.localScale = fullScale * Mathf.Lerp(1f, 0.3f, k * k);
            });
            if (runner != null)
            {
                Puff(mouth, 3, 0.3f);
                runner.gameObject.SetActive(false);
            }
            onInside();
        }

        /// <summary>
        /// Narración breve durante la presentación. Las líneas están en
        /// StreamingAssets/Contenido/Dialogos/&lt;id del reto&gt;_dinamica_&lt;parte&gt;.txt; si el archivo no existe, se omite.
        /// El diálogo se puede saltar con Esc o la X, como cualquier otro.
        /// </summary>
        private IEnumerator Narrate(string part)
        {
            var dm = DialogueManager.Instance;
            if (dm == null || dm.IsRunning || Ctx.reto == null) yield break;
            string file = $"{Ctx.reto.id.ToLowerInvariant()}_dinamica_{part}.txt";
            if (!System.IO.File.Exists(System.IO.Path.Combine(ContentRepository.DialoguesRoot, file))) yield break;

            bool done = false;
            // Al terminar, el diálogo devuelve el juego a exploración; se vuelve de inmediato
            // (en el mismo cuadro) a reto para que el personaje siga quieto durante la animación.
            System.Action finish = () =>
            {
                done = true;
                if (IsRunning && GameManager.Instance != null) GameManager.Instance.EnterChallenge();
            };
            dm.PlayFile(file, finish, finish);
            while (!done && IsRunning) yield return null;
        }

        /// <summary>
        /// Lugar del cofre: cerca del habitante, sin tapar al personaje y preferiblemente a su
        /// altura o más abajo, para que no quede oculto tras la barra superior de la pregunta.
        /// </summary>
        private Vector2 FindChestPoint()
        {
            var avoid = new List<Vector2>();
            if (player != null) avoid.Add(player.position);
            if (Ctx.giver != null) avoid.Add(Ctx.giver.position);
            float maxY = (player != null ? player.position.y : Center.y) + 0.3f;
            Vector2 fallback = Center;
            bool found = false;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                if (!WorldSpawner.TryFindPoint(Center, 1.4f, 2.6f, avoid, 1.1f, out var p)) continue;
                if (!found) { fallback = p; found = true; }
                if (p.y <= maxY) return p;
            }
            return fallback;
        }

        private IEnumerator JumpOut(ChaseRunner runner, Vector2 from, Vector2 to, System.Action onLanded)
        {
            if (runner == null) { onLanded(); yield break; }
            var rb = runner.GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = false;
            runner.transform.position = from;
            runner.gameObject.SetActive(true);
            runner.Animate(to - from);
            Vector3 fullScale = runner.transform.localScale;
            float duration = Mathf.Clamp(Vector2.Distance(from, to) * 0.12f, 0.45f, 0.8f);
            float height = 1.2f + Vector2.Distance(from, to) * 0.12f;

            yield return Animate(duration, k =>
            {
                if (runner == null) return;
                Vector2 p = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * height;
                runner.transform.position = p;
                runner.transform.localScale = fullScale * Mathf.Lerp(0.4f, 1f, Mathf.Min(1f, k * 3f));
            });

            if (runner != null)
            {
                runner.transform.position = to;
                runner.transform.localScale = fullScale;
                if (rb != null) { rb.simulated = true; rb.position = to; }
                runner.Animate(Vector2.zero);
                runner.Scripted = false;
                Puff(to + Vector2.down * 0.2f, 4, 0.4f);
            }
            onLanded();
        }

        /// <summary>Nubecitas de polvo que se expanden y desaparecen.</summary>
        private void Puff(Vector2 at, int count, float spread)
        {
            if (puffSprite == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Polvo");
                effects.Add(go);
                go.transform.position = at;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = puffSprite;
                sr.color = new Color(1f, 0.98f, 0.92f, 0.9f);
                sr.sortingLayerName = "Player";
                sr.sortingOrder = 32000;
                Vector2 dir = Random.insideUnitCircle.normalized;
                StartCoroutine(PuffRoutine(go, sr, at, at + dir * spread * Random.Range(0.6f, 1f), Random.Range(0.08f, 0.16f)));
            }
        }

        private IEnumerator PuffRoutine(GameObject go, SpriteRenderer sr, Vector2 from, Vector2 to, float size)
        {
            yield return Animate(0.45f, k =>
            {
                if (go == null) return;
                go.transform.position = Vector2.Lerp(from, to, 1f - (1f - k) * (1f - k));
                go.transform.localScale = Vector3.one * size * Mathf.Lerp(1f, 2.2f, k);
                var c = sr.color; c.a = 0.9f * (1f - k); sr.color = c;
            });
            effects.Remove(go);
            if (go != null) Destroy(go);
        }

        /// <summary>Ejecuta una animación de duración fija (0→1); se detiene durante la pausa.</summary>
        private IEnumerator Animate(float duration, System.Action<float> step)
        {
            float t = 0f;
            while (t < duration)
            {
                if (GameManager.Instance == null || !GameManager.Instance.IsPaused) t += Time.deltaTime;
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
                if (GameManager.Instance == null || !GameManager.Instance.IsPaused) t += Time.deltaTime;
                yield return null;
            }
        }

        private void Update()
        {
            if (!IsRunning || player == null) return;

            ChaseRunner nearest = null;
            float best = catchDistance;
            foreach (var r in runners)
            {
                if (r == null) continue;
                float d = Vector2.Distance(player.position, r.transform.position);
                if (d < best) { best = d; nearest = r; }
            }

            ShowIndicator(nearest != null ? nearest.transform : null);

            if (nearest != null && InteractPressed)
            {
                var runner = nearest;
                runner.Hold(true);
                int i = runner.Index;
                OpenPrompt($"Pollo {TintNames[i % TintNames.Length]}",
                    $"Este pollo lleva la respuesta:\n\n{Ctx.options[i]}",
                    "¡Atrapar!", "Dejar ir",
                    () => StartCoroutine(Outro(i)),
                    () => { if (runner != null) { runner.Hold(false); runner.Scare(); } });
            }
        }
    }
}

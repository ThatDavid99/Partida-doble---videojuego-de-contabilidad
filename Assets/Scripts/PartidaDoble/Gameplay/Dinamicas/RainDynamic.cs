using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Lluvia de respuestas («La embotelladora»): una máquina de jugos deja caer botellas por sus
    /// boquillas; cada botella lleva una respuesta en la etiqueta. El usuario mueve la canasta para
    /// atrapar solo la correcta; las que llegan al piso se rompen con una salpicadura.
    /// Los adornos (tubería, boquillas, piso, narración) se crean en tiempo de ejecución.
    /// </summary>
    public class RainDynamic : ChallengeDynamic
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI situationText;
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private GameObject timerRoot;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private RectTransform playArea;
        [SerializeField] private RectTransform basket;
        [SerializeField] private RainToken tokenTemplate;
        [SerializeField] private float basketSpeed = 1100f;
        [SerializeField] private float fallSpeed = 170f;
        [SerializeField] private float spawnEvery = 1.5f;

        private static readonly Color Juice = new Color(1f, 0.62f, 0.2f);
        private static readonly Color Label = new Color(1f, 0.93f, 0.74f);
        private static readonly Color Metal = new Color(0.55f, 0.62f, 0.7f);
        private static readonly Color Wall = new Color(0.86f, 0.9f, 0.86f);

        private ComponentPool<RainToken> pool;
        private readonly List<RainToken> falling = new List<RainToken>();
        private readonly List<int> bag = new List<int>();
        private float spawnTimer;
        private int spawned;
        private Vector2 lastMouse;

        private bool introPlaying;
        private bool catching;
        private string lastIntroReto;

        // Adornos creados en tiempo de ejecución
        private bool decorated;
        private RectTransform effects;
        private RectTransform[] nozzles;
        private Vector2[] nozzleHome;
        private int lastNozzle = -1;
        private float floorTop;
        private PanelNarrator narrator;

        public override string Id => "lluvia";

        public override string Instructions(ChallengeData reto) =>
            "La embotelladora de jugos del laboratorio marca cada botella con una fórmula en su etiqueta. " +
            "Mueve la canasta con A y D, con las flechas o con el ratón, y atrapa solo la botella con la fórmula correcta. " +
            "Las demás se romperán al caer, pero si atrapas una incorrecta deberás repetir el reto.";

        public override bool HoldsTimer => introPlaying || catching;

        private void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        protected override void OnBegin()
        {
            if (pool == null) pool = new ComponentPool<RainToken>(tokenTemplate, playArea, 4);
            root.SetActive(true);
            if (situationText != null) situationText.text = Ctx.reto.situacion;
            questionText.text = Ctx.reto.pregunta;
            basket.anchoredPosition = new Vector2(0, basket.anchoredPosition.y);
            basket.localScale = Vector3.one;
            bag.Clear();
            spawned = 0;
            spawnTimer = 0.3f;
            catching = false;
            if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();

            Decorate();
            StartCoroutine(Intro());
        }

        protected override void OnEnd()
        {
            StopAllCoroutines();
            if (narrator != null) narrator.Hide();
            foreach (var t in falling) pool.Release(t);
            falling.Clear();
            ClearEffects();
            ResetNozzles();
            basket.localScale = Vector3.one;
            introPlaying = catching = false;
            root.SetActive(false);
        }

        public override void SetTimer(bool visible, float seconds)
        {
            if (timerRoot != null) timerRoot.SetActive(visible);
            if (!visible || timerText == null) return;
            int s = Mathf.CeilToInt(seconds);
            timerText.text = $"Tiempo: {s / 60:00}:{s % 60:00}";
            timerText.color = s <= 10 ? new Color(0.75f, 0.2f, 0.2f) : new Color(0.42f, 0.26f, 0.2f);
        }

        // ------------------------------------------------------------ Presentación

        private IEnumerator Intro()
        {
            introPlaying = true;
            bool repeat = lastIntroReto == Ctx.reto.id;
            lastIntroReto = Ctx.reto.id;

            if (!repeat && narrator != null)
                yield return narrator.Play($"{Ctx.reto.id.ToLowerInvariant()}_dinamica_antes.txt", Ctx.reto.personaje);

            // La máquina arranca: las boquillas tiemblan y sueltan unas gotas
            AudioManager.Instance.Play(Sfx.Click);
            yield return DynamicFx.Tween(repeat ? 0.4f : 0.9f, k =>
            {
                for (int i = 0; i < nozzles.Length; i++)
                    nozzles[i].anchoredPosition = nozzleHome[i] + Vector2.right * Mathf.Sin(k * 50f + i) * 5f * (1f - k);
            });
            ResetNozzles();
            for (int i = 0; i < nozzles.Length; i++)
                DynamicFx.Burst(this, effects, NozzleMouth(i), 5, Juice, 160f, 1200f, 12f, 0.5f);
            yield return DynamicFx.Wait(0.4f);

            introPlaying = false;
        }

        // ------------------------------------------------------------ Juego

        private void Update()
        {
            if (!IsRunning) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.IsPaused) return;
            if (introPlaying || catching) return;

            float dt = Time.deltaTime;
            Rect area = playArea.rect;
            MoveBasket(dt, area);

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                Spawn(area);
                spawnTimer = spawnEvery;
            }

            Rect basketRect = RectOf(basket);
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var t = falling[i];
                var rt = (RectTransform)t.transform;
                t.Age += dt;
                // Sale de la boquilla creciendo y luego cae balanceándose
                float grow = Mathf.Clamp01(t.Age / 0.22f);
                float s = Mathf.LerpUnclamped(0.4f, 1f, DynamicFx.EaseOutBack(grow));
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t.Age * 3f + t.Index) * 6f);
                rt.anchoredPosition += Vector2.down * t.Speed * dt * Mathf.Lerp(0.3f, 1f, grow);

                Rect tokenRect = RectOf(rt);
                if (tokenRect.Overlaps(basketRect))
                {
                    falling.RemoveAt(i);
                    StartCoroutine(Catch(t));
                    return;
                }

                // Llega al piso: la botella se rompe con una salpicadura.
                if (tokenRect.yMin < floorTop)
                {
                    falling.RemoveAt(i);
                    Splash(new Vector2(tokenRect.center.x, floorTop) - playArea.rect.center);
                    pool.Release(t);
                }
            }
        }

        private IEnumerator Catch(RainToken token)
        {
            catching = true;
            AudioManager.Instance.Play(Sfx.Click);
            var rt = (RectTransform)token.transform;
            Vector2 from = rt.anchoredPosition;
            Vector2 to = basket.anchoredPosition + Vector2.up * 30f;
            float s0 = rt.localScale.x;
            yield return DynamicFx.Tween(0.25f, k =>
            {
                rt.anchoredPosition = Vector2.Lerp(from, to, k);
                float s = Mathf.Lerp(s0, 0.25f, k);
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0, 0, 25f * k);
            });
            pool.Release(token);
            DynamicFx.Burst(this, effects, to - Vector2.zero, 12, new Color(1f, 0.92f, 0.5f), 360f, 600f, 14f, 0.55f);
            effects.SetAsLastSibling();
            yield return DynamicFx.Tween(0.3f, k =>
            {
                float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.18f;
                basket.localScale = new Vector3(s, 1f / Mathf.Max(0.8f, s), 1f);
            });
            basket.localScale = Vector3.one;
            yield return DynamicFx.Wait(0.35f);
            catching = false;
            Pick(token.Index); // OnEnd libera las demás botellas
        }

        private void MoveBasket(float dt, Rect area)
        {
            var kb = Keyboard.current;
            float input = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input += 1f;
            }

            // Todo se calcula en el espacio local del área de juego (playArea).
            Vector2 anchorRef = AnchorRef(basket);
            Vector2 pos = basket.anchoredPosition + anchorRef;
            if (Mathf.Abs(input) > 0f) pos.x += input * basketSpeed * dt;
            else if (Mouse.current != null)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                if ((m - lastMouse).sqrMagnitude > 1f &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(playArea, m, null, out var local))
                    pos.x = local.x;
                lastMouse = m;
            }

            float half = basket.rect.width * 0.5f;
            pos.x = Mathf.Clamp(pos.x, area.xMin + half, area.xMax - half);
            basket.anchoredPosition = pos - anchorRef;
        }

        private void Spawn(Rect area)
        {
            if (bag.Count == 0)
            {
                // Cada ronda incluye las cuatro opciones en orden aleatorio.
                for (int i = 0; i < Ctx.options.Length; i++) bag.Add(i);
                for (int i = bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
            }

            int index = bag[0];
            bag.RemoveAt(0);

            // Boquilla distinta de la anterior
            int n;
            do n = Random.Range(0, nozzles.Length); while (n == lastNozzle && nozzles.Length > 1);
            lastNozzle = n;

            var token = pool.Get();
            DecorateToken(token);
            var rt = (RectTransform)token.transform;
            rt.localScale = Vector3.one * 0.4f;
            rt.localRotation = Quaternion.identity;
            float half = rt.rect.width * 0.5f;
            Vector2 mouthAnchored = NozzleMouth(n);
            Vector2 local = mouthAnchored + playArea.rect.center;
            local.x = Mathf.Clamp(local.x, area.xMin + half, area.xMax - half);
            local.y -= rt.rect.height * 0.5f;
            rt.anchoredPosition = local - AnchorRef(rt);
            float speed = fallSpeed * Mathf.Min(1.5f, 1f + spawned * 0.03f);
            token.Setup(index, Ctx.options[index], speed);
            falling.Add(token);
            spawned++;
            StartCoroutine(Pump(n));
            effects.SetAsLastSibling();
        }

        // ------------------------------------------------------------ Efectos

        private IEnumerator Pump(int n)
        {
            var rt = nozzles[n];
            yield return DynamicFx.Tween(0.22f, k =>
            {
                float sy = 1f - Mathf.Sin(k * Mathf.PI) * 0.25f;
                rt.localScale = new Vector3(1f + (1f - sy) * 0.5f, sy, 1f);
            });
            rt.localScale = Vector3.one;
        }

        private void Splash(Vector2 anchored)
        {
            DynamicFx.Burst(this, effects, anchored + Vector2.up * 8f, 12, Juice, 330f, 1100f, 14f, 0.55f);
            DynamicFx.Burst(this, effects, anchored + Vector2.up * 8f, 5, new Color(0.85f, 0.95f, 1f, 0.9f), 260f, 1100f, 9f, 0.45f); // vidrio
            effects.SetAsLastSibling();
        }

        private void ClearEffects()
        {
            if (effects == null) return;
            for (int i = effects.childCount - 1; i >= 0; i--) Destroy(effects.GetChild(i).gameObject);
        }

        private void ResetNozzles()
        {
            if (nozzles == null) return;
            for (int i = 0; i < nozzles.Length; i++)
            {
                nozzles[i].anchoredPosition = nozzleHome[i];
                nozzles[i].localScale = Vector3.one;
            }
        }

        /// <summary>Punto de salida de una boquilla (anclaje centrado en el área de juego).</summary>
        private Vector2 NozzleMouth(int i) => nozzleHome[i] + Vector2.down * 46f;

        // ------------------------------------------------------------ Adornos (una sola vez)

        private void Decorate()
        {
            if (decorated) return;
            decorated = true;
            Rect area = playArea.rect;
            Vector2 c = area.center;
            var tokenImg = tokenTemplate.GetComponent<Image>();
            Sprite panelSprite = tokenImg != null ? tokenImg.sprite : null;
            TMP_FontAsset font = questionText != null ? questionText.font : null;

            if (playArea.TryGetComponent<Image>(out var wallImg)) wallImg.color = Wall;

            // Azulejos de la pared del laboratorio
            for (int i = 1; i < 6; i++)
            {
                var line = DynamicFx.MakeImage("Junta", playArea, null, new Color(1f, 1f, 1f, 0.35f));
                line.rectTransform.anchoredPosition = new Vector2(0f, area.yMin + i * area.height / 6f) - c;
                line.rectTransform.sizeDelta = new Vector2(area.width, 3f);
                line.transform.SetSiblingIndex(0);
            }

            // Piso
            var floor = DynamicFx.MakeImage("Piso", playArea, panelSprite, new Color(0.62f, 0.5f, 0.42f));
            floorTop = area.yMin + 30f;
            floor.rectTransform.anchoredPosition = new Vector2(0f, area.yMin + 15f) - c;
            floor.rectTransform.sizeDelta = new Vector2(area.width + 20f, 34f);
            floor.transform.SetSiblingIndex(0);

            // Tubería con tres boquillas
            var pipe = DynamicFx.MakeImage("Tuberia", playArea, panelSprite, Metal);
            pipe.rectTransform.anchoredPosition = new Vector2(0f, area.yMax - 24f) - c;
            pipe.rectTransform.sizeDelta = new Vector2(area.width + 20f, 48f);
            var pipeLabel = DynamicFx.MakeText("Rotulo", pipe.rectTransform, "EMBOTELLADORA DE JUGOS", 20, new Color(0.95f, 0.97f, 1f), TextAlignmentOptions.Center, font);
            DynamicFx.Stretch(pipeLabel.rectTransform, 10, 4, 10, 4);

            float[] xs = { -480f, 0f, 480f };
            nozzles = new RectTransform[xs.Length];
            nozzleHome = new Vector2[xs.Length];
            for (int i = 0; i < xs.Length; i++)
            {
                var nz = DynamicFx.MakeImage($"Boquilla{i + 1}", playArea, panelSprite, new Color(0.45f, 0.52f, 0.6f));
                nz.rectTransform.pivot = new Vector2(0.5f, 1f);
                nozzleHome[i] = new Vector2(xs[i], area.yMax - 44f) - c;
                nz.rectTransform.anchoredPosition = nozzleHome[i];
                nz.rectTransform.sizeDelta = new Vector2(84f, 46f);
                var drop = DynamicFx.MakeImage("Gota", nz.rectTransform, DynamicFx.Circle(), Juice);
                drop.rectTransform.anchorMin = drop.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                drop.rectTransform.sizeDelta = new Vector2(16f, 16f);
                nozzles[i] = nz.rectTransform;
            }
            // Las boquillas se ven delante de las botellas que salen de ellas
            // (las botellas se crean después; se reordenan al aparecer cada una).

            // Capa de efectos (salpicaduras, destellos) por encima de todo
            var fx = new GameObject("Efectos", typeof(RectTransform));
            fx.transform.SetParent(playArea, false);
            effects = (RectTransform)fx.transform;
            DynamicFx.Stretch(effects);

            narrator = new PanelNarrator(playArea, panelSprite, font, new Vector2(0f, -40f));
        }

        /// <summary>Da a la ficha aspecto de botella con etiqueta (una sola vez por ficha).</summary>
        private void DecorateToken(RainToken token)
        {
            var tr = token.transform;
            if (tr.Find("Tapa") != null) return;
            if (token.TryGetComponent<Image>(out var img)) img.color = Label;

            var neck = DynamicFx.MakeImage("Cuello", tr, null, new Color(0.75f, 0.9f, 0.85f, 0.95f));
            neck.rectTransform.anchorMin = neck.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            neck.rectTransform.pivot = new Vector2(0.5f, 0f);
            neck.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            neck.rectTransform.sizeDelta = new Vector2(46f, 24f);
            neck.transform.SetSiblingIndex(0);

            var cap = DynamicFx.MakeImage("Tapa", tr, null, new Color(0.85f, 0.28f, 0.22f));
            cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            cap.rectTransform.pivot = new Vector2(0.5f, 0f);
            cap.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            cap.rectTransform.sizeDelta = new Vector2(56f, 14f);

            var stripe = DynamicFx.MakeImage("Franja", tr, null, new Color(Juice.r, Juice.g, Juice.b, 0.55f));
            stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(1f, 0f);
            stripe.rectTransform.pivot = new Vector2(0.5f, 0f);
            stripe.rectTransform.offsetMin = new Vector2(10f, 8f);
            stripe.rectTransform.offsetMax = new Vector2(-10f, 16f);
        }

        // ------------------------------------------------------------ Geometría

        /// <summary>Rectángulo de un hijo de playArea expresado en el espacio local de playArea.</summary>
        private static Rect RectOf(RectTransform rt)
        {
            Vector2 size = rt.rect.size;
            Vector2 p = AnchorRef(rt) + rt.anchoredPosition - Vector2.Scale(size, rt.pivot);
            return new Rect(p, size);
        }

        /// <summary>Punto de referencia de los anclajes del hijo dentro del rect local de su padre.</summary>
        private static Vector2 AnchorRef(RectTransform rt)
        {
            var parent = rt.parent as RectTransform;
            if (parent == null) return Vector2.zero;
            Rect pr = parent.rect;
            Vector2 a = (rt.anchorMin + rt.anchorMax) * 0.5f;
            return new Vector2(Mathf.Lerp(pr.xMin, pr.xMax, a.x), Mathf.Lerp(pr.yMin, pr.yMax, a.y));
        }
    }
}

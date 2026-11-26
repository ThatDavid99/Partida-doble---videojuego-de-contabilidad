using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Puntería: las cuatro respuestas pasan como dianas por carriles a distinta velocidad.
    /// El usuario hace clic sobre la diana que tiene la respuesta correcta.
    /// </summary>
    public class PunteriaDynamic : ScreenDynamic
    {
        [SerializeField] private RectTransform area;
        [SerializeField] private Button[] targets = new Button[4];
        [SerializeField] private TextMeshProUGUI[] labels = new TextMeshProUGUI[4];
        [SerializeField] private float minSpeed = 170f;
        [SerializeField] private float maxSpeed = 300f;
        [SerializeField] private float speedUpPerSecond = 4f;

        private float[] velocity = new float[4];
        private float elapsed;

        public override string Id => "punteria";

        public override string Instructions(ChallengeData reto) =>
            "Las respuestas pasarán como dianas en movimiento. Haz clic sobre la diana que tenga la respuesta correcta. " +
            "¡Apunta bien: el primer clic cuenta!";

        protected override void Setup()
        {
            elapsed = 0f;
            Rect r = area.rect;
            int n = Mathf.Min(Ctx.options.Length, targets.Length);
            float laneH = r.height / Mathf.Max(1, n);
            for (int i = 0; i < targets.Length; i++)
            {
                bool has = i < n;
                targets[i].gameObject.SetActive(has);
                if (!has) continue;
                int idx = i;
                labels[i].text = Ctx.options[i];
                targets[i].image.color = OptionColors[i % OptionColors.Length];
                targets[i].onClick.RemoveAllListeners();
                targets[i].onClick.AddListener(() => Choose(idx));

                var rt = (RectTransform)targets[i].transform;
                float half = rt.rect.width * 0.5f;
                float x = Random.Range(r.xMin + half, r.xMax - half);
                float y = r.yMax - laneH * (i + 0.5f);
                rt.anchoredPosition = new Vector2(x, y) - AnchorRef(rt);
                float speed = Random.Range(minSpeed, maxSpeed);
                velocity[i] = Random.value < 0.5f ? -speed : speed;
            }
            SetStatus("Haz clic en la diana correcta");
        }

        private void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            float boost = 1f + Mathf.Min(0.6f, elapsed * speedUpPerSecond / 100f);
            Rect r = area.rect;
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i].gameObject.activeSelf) continue;
                var rt = (RectTransform)targets[i].transform;
                Vector2 anchorRef = AnchorRef(rt);
                Vector2 p = rt.anchoredPosition + anchorRef;
                float half = rt.rect.width * 0.5f;
                p.x += velocity[i] * boost * dt;
                if (p.x < r.xMin + half) { p.x = r.xMin + half; velocity[i] = Mathf.Abs(velocity[i]); }
                if (p.x > r.xMax - half) { p.x = r.xMax - half; velocity[i] = -Mathf.Abs(velocity[i]); }
                rt.anchoredPosition = p - anchorRef;
            }
        }

        /// <summary>Punto de referencia de los anclajes del hijo dentro del rect local del área.</summary>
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

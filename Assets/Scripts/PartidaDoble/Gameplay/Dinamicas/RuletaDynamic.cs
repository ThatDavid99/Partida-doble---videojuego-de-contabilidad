using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Ruleta («Selector de sistemas de costeo»): una máquina de la planta con una rueda de cuatro
    /// colores; cada color es una respuesta. La máquina se enciende (luces, engranajes), la rueda gira
    /// con velocidad variable y el usuario la detiene (botón o Espacio) en el color correcto.
    /// Los adornos (carcasa, luces, engranajes, narración) se crean en tiempo de ejecución.
    /// </summary>
    public class RuletaDynamic : ScreenDynamic
    {
        [SerializeField] private RectTransform wheel;
        [SerializeField] private Image[] segments = new Image[4];
        [SerializeField] private Image[] legendSwatches = new Image[4];
        [SerializeField] private TextMeshProUGUI[] legendTexts = new TextMeshProUGUI[4];
        [SerializeField] private Image[] legendBackgrounds = new Image[4];
        [SerializeField] private Button stopButton;
        [SerializeField] private float speed = 200f;

        private static readonly Color BulbOff = new Color(0.45f, 0.35f, 0.3f);
        private static readonly Color BulbOn = new Color(1f, 0.92f, 0.5f);
        private static readonly Color Metal = new Color(0.55f, 0.62f, 0.7f);

        private float angle;
        private float currentSpeed;
        private bool spinning;
        private bool poweredOn;
        private int lastSegment = -1;
        private float pointerKick;
        private float flashTimer;
        private string lastIntroReto;

        // Adornos creados en tiempo de ejecución
        private bool decorated;
        private RectTransform area;
        private RectTransform pointer;
        private readonly List<Image> bulbs = new List<Image>();
        private RectTransform gearBig;
        private RectTransform gearSmall;
        private PanelNarrator narrator;

        public override string Id => "ruleta";

        public override string Instructions(ChallengeData reto) =>
            "La Jefa de Planta va a encender el Selector de Sistemas de Costeo, la máquina que pone en marcha la línea de producción del pedido. " +
            "Cada color de su ruleta es un sistema: pulsa «¡Detener!» o la barra espaciadora cuando la flecha apunte al color del sistema correcto. " +
            "Ojo: la ruleta acelera y frena sola.";

        public override bool HoldsTimer => !poweredOn;

        protected override void Setup()
        {
            int n = Mathf.Min(Ctx.options.Length, segments.Length);
            for (int i = 0; i < segments.Length; i++)
            {
                Color c = OptionColors[i % OptionColors.Length];
                segments[i].color = c;
                legendSwatches[i].color = c;
                legendBackgrounds[i].gameObject.SetActive(i < n);
                legendBackgrounds[i].color = Color.white;
                legendBackgrounds[i].transform.localScale = Vector3.one;
                if (i < n) legendTexts[i].text = Ctx.options[i];
            }

            Decorate();
            angle = Random.Range(0f, 360f);
            wheel.localEulerAngles = new Vector3(0, 0, angle);
            spinning = false;
            poweredOn = false;
            currentSpeed = 0f;
            lastSegment = -1;
            flashTimer = 0f;
            foreach (var b in bulbs) b.color = BulbOff;
            stopButton.interactable = false;
            stopButton.transform.localScale = Vector3.one;
            stopButton.onClick.RemoveAllListeners();
            stopButton.onClick.AddListener(Stop);
            StartCoroutine(Intro());
        }

        protected override void Cleanup()
        {
            if (narrator != null) narrator.Hide();
            spinning = false;
        }

        // ------------------------------------------------------------ Presentación: la máquina arranca

        private IEnumerator Intro()
        {
            bool repeat = lastIntroReto == Ctx.reto.id;
            lastIntroReto = Ctx.reto.id;
            SetStatus(repeat ? "Reiniciando el selector…" : "");

            if (!repeat && narrator != null)
                yield return narrator.Play($"{Ctx.reto.id.ToLowerInvariant()}_dinamica_antes.txt", Ctx.reto.personaje);

            SetStatus("Encendiendo el selector…");
            // Las luces se encienden una por una
            for (int i = 0; i < bulbs.Count; i++)
            {
                bulbs[i].color = BulbOn;
                if (i % 4 == 0) AudioManager.Instance.Play(Sfx.Click);
                yield return DynamicFx.Wait(repeat ? 0.015f : 0.04f);
            }
            // La rueda toma velocidad
            float target = speed;
            yield return DynamicFx.Tween(repeat ? 0.5f : 1.2f, k =>
            {
                currentSpeed = Mathf.Lerp(0f, target, k * k);
                Rotate(Time.deltaTime);
            });

            poweredOn = true;
            spinning = true;
            stopButton.interactable = true;
            SetStatus("Detén la ruleta en el color correcto (botón o Espacio)");
        }

        // ------------------------------------------------------------ Giro

        private void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            AnimateDecor(dt);
            if (!spinning) return;

            // Velocidad variable: acelera y frena suavemente.
            currentSpeed = speed * (1f + 0.32f * Mathf.Sin(Time.time * 0.9f) + 0.12f * Mathf.Sin(Time.time * 2.3f));
            Rotate(dt);
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Stop();
        }

        private void Rotate(float dt)
        {
            if (DynamicFx.Paused) return;
            angle = Mathf.Repeat(angle + currentSpeed * dt, 360f);
            wheel.localEulerAngles = new Vector3(0, 0, angle);
            int seg = Mathf.FloorToInt(angle / (360f / segments.Length)) % segments.Length;
            if (seg != lastSegment)
            {
                lastSegment = seg;
                pointerKick = 1f; // la flecha «tropieza» con cada separación
            }
        }

        private void AnimateDecor(float dt)
        {
            // Flecha
            pointerKick = Mathf.MoveTowards(pointerKick, 0f, dt * 7f);
            if (pointer != null) pointer.localEulerAngles = new Vector3(0, 0, -14f * pointerKick);

            // Engranajes (giran según la velocidad de la rueda)
            float spinFactor = spinning || !poweredOn ? currentSpeed : 0f;
            if (gearBig != null) gearBig.Rotate(0, 0, -spinFactor * 0.6f * dt);
            if (gearSmall != null) gearSmall.Rotate(0, 0, spinFactor * 1.1f * dt);

            // Luces: «persecución» mientras gira y destellos al detenerse
            if (!poweredOn || bulbs.Count == 0) return;
            if (spinning)
            {
                int head = Mathf.FloorToInt(Time.time * 14f) % bulbs.Count;
                for (int i = 0; i < bulbs.Count; i++)
                {
                    int d = (head - i + bulbs.Count) % bulbs.Count;
                    bulbs[i].color = d < 3 ? BulbOn : Color.Lerp(BulbOff, BulbOn, 0.35f);
                }
            }
            else if (flashTimer > 0f)
            {
                flashTimer -= dt;
                bool on = Mathf.FloorToInt(flashTimer * 8f) % 2 == 0;
                foreach (var b in bulbs) b.color = on ? BulbOn : BulbOff;
            }
        }

        private void Stop()
        {
            if (!Active || !spinning) return;
            spinning = false;
            stopButton.interactable = false;
            AudioManager.Instance.Play(Sfx.Click);
            int index = IndexUnderPointer();
            flashTimer = 1.1f;
            SetStatus($"Se detuvo en: {Ctx.options[index]}");
            StartCoroutine(StopRoutine(index));
        }

        private IEnumerator StopRoutine(int index)
        {
            // La palanca se hunde y la rueda se sacude un poco al frenar (sin cambiar de color).
            float stopAngle = angle;
            var lever = stopButton.transform;
            yield return DynamicFx.Tween(0.35f, k =>
            {
                float s = 1f - Mathf.Sin(k * Mathf.PI) * 0.12f;
                lever.localScale = new Vector3(s, s, 1f);
                float wobble = Mathf.Sin(k * Mathf.PI * 3f) * 5f * (1f - k);
                wheel.localEulerAngles = new Vector3(0, 0, stopAngle + wobble);
            });
            wheel.localEulerAngles = new Vector3(0, 0, stopAngle);

            if (pointer != null && area != null)
                DynamicFx.Burst(this, area, DynamicFx.CenterAnchored(area, pointer.position), 12, BulbOn, 380f, 700f, 14f, 0.6f);

            // La opción elegida se resalta y late
            var row = legendBackgrounds[index];
            row.color = new Color(1f, 0.9f, 0.6f);
            yield return DynamicFx.Tween(0.6f, k =>
            {
                float s = 1f + Mathf.Sin(k * Mathf.PI * 2f) * 0.05f;
                row.transform.localScale = new Vector3(s, s, 1f);
            });
            row.transform.localScale = Vector3.one;
            yield return DynamicFx.Wait(0.3f);
            Choose(index);
        }

        /// <summary>
        /// El segmento i cubre (en sentido horario desde arriba) los grados [90·i, 90·i+90) de la rueda.
        /// Al girar la rueda «angle» grados en sentido antihorario, bajo la flecha superior queda el grado «angle».
        /// </summary>
        public int IndexUnderPointer()
        {
            int n = Mathf.Min(Ctx.options.Length, segments.Length);
            float slice = 360f / segments.Length;
            int i = Mathf.FloorToInt(Mathf.Repeat(angle, 360f) / slice) % segments.Length;
            return Mathf.Clamp(i, 0, n - 1);
        }

        // ------------------------------------------------------------ Adornos (una sola vez)

        private void Decorate()
        {
            if (decorated) return;
            decorated = true;
            area = (RectTransform)wheel.parent;
            var p = area.Find("Flecha");
            pointer = p != null ? (RectTransform)p : null;
            Sprite panelSprite = legendBackgrounds[0] != null ? legendBackgrounds[0].sprite : null;
            TMP_FontAsset font = legendTexts[0] != null ? legendTexts[0].font : null;
            Vector2 center = wheel.anchoredPosition;

            // Carcasa metálica detrás de la rueda
            var rim = area.Find("Borde");
            var body = DynamicFx.MakeImage("Carcasa", area, panelSprite, Metal);
            body.rectTransform.anchoredPosition = center + new Vector2(0f, -20f);
            body.rectTransform.sizeDelta = new Vector2(580f, 560f);
            body.transform.SetSiblingIndex(rim != null ? rim.GetSiblingIndex() : 0);

            // Engranajes al costado
            gearBig = DynamicFx.MakeImage("Engranaje", area, DynamicFx.Gear(), new Color(0.6f, 0.5f, 0.42f)).rectTransform;
            gearBig.anchoredPosition = center + new Vector2(-245f, -215f);
            gearBig.sizeDelta = new Vector2(100f, 100f);
            gearBig.SetSiblingIndex(body.transform.GetSiblingIndex() + 1);
            gearSmall = DynamicFx.MakeImage("EngranajeChico", area, DynamicFx.Gear(), new Color(0.7f, 0.58f, 0.46f)).rectTransform;
            gearSmall.anchoredPosition = center + new Vector2(245f, -220f);
            gearSmall.sizeDelta = new Vector2(80f, 80f);
            gearSmall.SetSiblingIndex(body.transform.GetSiblingIndex() + 1);

            // Luces alrededor de la rueda
            const int count = 18;
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                float deg = a * Mathf.Rad2Deg;
                if (deg < 35f || deg > 325f) continue; // arriba queda la flecha
                var bulb = DynamicFx.MakeImage($"Luz{i}", area, DynamicFx.Circle(), BulbOff);
                bulb.rectTransform.anchoredPosition = center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 262f;
                bulb.rectTransform.sizeDelta = new Vector2(22f, 22f);
                bulb.transform.SetSiblingIndex(body.transform.GetSiblingIndex() + 1);
                bulbs.Add(bulb);
            }

            narrator = new PanelNarrator(area, panelSprite, font, new Vector2(0f, -170f));
        }
    }
}

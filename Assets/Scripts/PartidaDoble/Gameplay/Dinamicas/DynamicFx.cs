using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Utilidades compartidas por las dinámicas para crear adornos y animaciones en tiempo de
    /// ejecución (sin depender de recursos extra en la escena).
    /// </summary>
    public static class DynamicFx
    {
        public static readonly Color Paper = new Color(1f, 0.97f, 0.88f);
        public static readonly Color Ink = new Color(0.36f, 0.2f, 0.15f);

        public static bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;

        // ------------------------------------------------------------ Animación

        /// <summary>Animación de duración fija (k de 0 a 1); se detiene durante la pausa.</summary>
        public static IEnumerator Tween(float duration, Action<float> step)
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

        /// <summary>Espera que se detiene durante la pausa.</summary>
        public static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!Paused) t += Time.deltaTime;
                yield return null;
            }
        }

        public static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        public static float EaseOut(float k) => 1f - (1f - k) * (1f - k);

        // ------------------------------------------------------------ Interfaz

        public static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            return img;
        }

        public static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Posición (anclaje centrado) dentro de <paramref name="parent"/> de un punto del mundo.</summary>
        public static Vector2 CenterAnchored(RectTransform parent, Vector3 world)
        {
            Vector2 local = parent.InverseTransformPoint(world);
            return local - parent.rect.center;
        }

        /// <summary>Chispas o gotas que salen disparadas desde un punto y se desvanecen (interfaz).</summary>
        public static void Burst(MonoBehaviour host, RectTransform parent, Vector2 at, int count, Color color, float speed = 420f,
            float gravity = 900f, float size = 14f, float life = 0.6f)
        {
            for (int i = 0; i < count; i++)
            {
                var img = MakeImage("Particula", parent, Circle(), color);
                img.rectTransform.sizeDelta = Vector2.one * size * UnityEngine.Random.Range(0.6f, 1.3f);
                img.rectTransform.anchoredPosition = at;
                Vector2 v = UnityEngine.Random.insideUnitCircle.normalized * speed * UnityEngine.Random.Range(0.5f, 1f) + Vector2.up * speed * 0.4f;
                host.StartCoroutine(ParticleRoutine(img, v, gravity, life * UnityEngine.Random.Range(0.8f, 1.2f)));
            }
        }

        private static IEnumerator ParticleRoutine(Image img, Vector2 v, float gravity, float life)
        {
            float t = 0f;
            Color c0 = img.color;
            while (t < life && img != null)
            {
                float dt = Paused ? 0f : Time.deltaTime;
                t += dt;
                v += Vector2.down * gravity * dt;
                img.rectTransform.anchoredPosition += v * dt;
                var c = c0;
                c.a = c0.a * Mathf.Clamp01(1f - t / life);
                img.color = c;
                yield return null;
            }
            if (img != null) UnityEngine.Object.Destroy(img.gameObject);
        }

        // ------------------------------------------------------------ Sprites generados

        private static Sprite circle;
        private static Sprite gear;

        /// <summary>Círculo de borde suave (sirve en interfaz y en el mundo: 1 unidad de diámetro).</summary>
        public static Sprite Circle()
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
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f));
                }
            tex.SetPixels(px);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circle;
        }

        /// <summary>Engranaje (blanco, para teñir) con agujero central.</summary>
        public static Sprite Gear()
        {
            if (gear != null) return gear;
            const int size = 96;
            const int teeth = 10;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - c, y + 0.5f - c);
                    float r = p.magnitude / c;
                    float ang = Mathf.Atan2(p.y, p.x);
                    bool tooth = Mathf.Repeat(ang / (Mathf.PI * 2f) * teeth, 1f) < 0.5f;
                    float outer = tooth ? 0.98f : 0.8f;
                    bool solid = r < outer && r > 0.22f;
                    px[y * size + x] = new Color(1f, 1f, 1f, solid ? 1f : 0f);
                }
            tex.SetPixels(px);
            tex.Apply();
            gear = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return gear;
        }
    }

    /// <summary>
    /// Cuadro de narración dentro del panel de un minijuego en pantalla (retrato, nombre y texto que
    /// aparece letra por letra). Las líneas se leen de StreamingAssets/Contenido/Dialogos/&lt;archivo&gt;.
    /// Se avanza con clic, Espacio o Enter, y avanza solo tras unos segundos.
    /// </summary>
    public class PanelNarrator
    {
        private readonly GameObject root;
        private readonly Image portrait;
        private readonly TextMeshProUGUI nameText;
        private readonly TextMeshProUGUI bodyText;
        private bool advanceRequested;

        public PanelNarrator(RectTransform panel, Sprite panelSprite, TMP_FontAsset font, Vector2 position, float width = 1240f)
        {
            var bg = DynamicFx.MakeImage("Narracion", panel, panelSprite, DynamicFx.Paper);
            bg.raycastTarget = true;
            var rt = bg.rectTransform;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(width, 230f);
            root = bg.gameObject;
            var btn = root.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => advanceRequested = true);

            var frame = DynamicFx.MakeImage("Marco", rt, panelSprite, new Color(0.86f, 0.64f, 0.44f));
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(110f, 0f);
            frt.sizeDelta = new Vector2(170f, 170f);
            portrait = DynamicFx.MakeImage("Retrato", frt, null, Color.white);
            portrait.preserveAspect = true;
            DynamicFx.Stretch(portrait.rectTransform, 16, 16, 16, 16);

            nameText = DynamicFx.MakeText("Nombre", rt, "", 30, DynamicFx.Ink, TextAlignmentOptions.MidlineLeft, font);
            var nrt = nameText.rectTransform;
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.offsetMin = new Vector2(220f, -64f);
            nrt.offsetMax = new Vector2(-30f, -18f);
            nameText.fontStyle = FontStyles.Bold;

            bodyText = DynamicFx.MakeText("Texto", rt, "", 28, DynamicFx.Ink, TextAlignmentOptions.TopLeft, font);
            DynamicFx.Stretch(bodyText.rectTransform, 220f, 46f, 30f, 70f);
            bodyText.enableAutoSizing = true;
            bodyText.fontSizeMin = 18;
            bodyText.fontSizeMax = 28;

            var hint = DynamicFx.MakeText("Continuar", rt, "Clic o Espacio para continuar", 20, new Color(0.55f, 0.36f, 0.27f),
                TextAlignmentOptions.BottomRight, font);
            var hrt = hint.rectTransform;
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = new Vector2(1f, 0f);
            hrt.pivot = new Vector2(0.5f, 0f);
            hrt.offsetMin = new Vector2(220f, 12f);
            hrt.offsetMax = new Vector2(-30f, 42f);
            root.SetActive(false);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        /// <summary>True si existe el archivo de narración.</summary>
        public static bool Exists(string file) =>
            !string.IsNullOrEmpty(file) && System.IO.File.Exists(System.IO.Path.Combine(ContentRepository.DialoguesRoot, file));

        /// <summary>Reproduce las líneas del archivo (si no existe, termina enseguida).</summary>
        public IEnumerator Play(string file, string defaultSpeaker)
        {
            if (!Exists(file)) yield break;
            var lines = ContentRepository.LoadDialogue(file);
            if (lines == null || lines.Count == 0) yield break;

            root.SetActive(true);
            root.transform.SetAsLastSibling();
            yield return DynamicFx.Tween(0.2f, k =>
            {
                float s = Mathf.LerpUnclamped(0.6f, 1f, DynamicFx.EaseOutBack(k));
                root.transform.localScale = new Vector3(s, s, 1f);
            });

            foreach (var line in lines)
            {
                string who = string.IsNullOrEmpty(line.personaje) ? defaultSpeaker : line.personaje;
                nameText.text = who;
                var sprite = PartidaDobleConfig.Instance != null ? PartidaDobleConfig.Instance.GetPortrait(who) : null;
                portrait.sprite = sprite;
                portrait.enabled = sprite != null;
                bodyText.text = line.texto;
                bodyText.maxVisibleCharacters = 0;
                bodyText.ForceMeshUpdate();
                int total = bodyText.textInfo.characterCount;
                advanceRequested = false;

                float shown = 0f;
                while (shown < total)
                {
                    if (!DynamicFx.Paused) shown += Time.deltaTime * 45f;
                    if (AdvancePressed()) shown = total;
                    bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                    yield return null;
                }
                bodyText.maxVisibleCharacters = total;
                yield return null;

                float wait = 0f;
                advanceRequested = false;
                while (wait < 4.5f && !AdvancePressed())
                {
                    if (!DynamicFx.Paused) wait += Time.deltaTime;
                    yield return null;
                }
                yield return null;
            }
            Hide();
        }

        private bool AdvancePressed()
        {
            if (DynamicFx.Paused) return false;
            if (advanceRequested) { advanceRequested = false; return true; }
            var kb = Keyboard.current;
            return kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
        }
    }
}

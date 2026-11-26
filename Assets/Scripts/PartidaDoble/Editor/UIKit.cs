using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble.EditorTools
{
    /// <summary>Utilidades para construir la interfaz desde el editor con el estilo de Sprout Lands.</summary>
    public static class UIKit
    {
        public const string UIPack = "Assets/Sprout Lands - UI Pack - Premium pack/";
        public const string Sheet = UIPack + "UI Sprites/ALL UI ASSETS on one sheet.png";
        public const string BigButton = UIPack + "UI Sprites/Other UI sprites/UI Big Play Button.png";
        public const string EmojiSheet = UIPack + "emojis/Emoji spritesheet.png";
        public const string Coins = UIPack + "UI Sprites/Icons/special icons/coins.png";
        // Pixelify Sans (licencia SIL OFL): fuente pixelada con tildes, eñes, ¿, ¡ y $.
        public const string FontPath = "Assets/PartidaDoble/Fuentes/PixelifySans SDF.asset";

        public static readonly Color TextBrown = new Color(0.55f, 0.36f, 0.27f);
        public static readonly Color TextDark = new Color(0.42f, 0.26f, 0.2f);
        public static readonly Color Dim = new Color(0.08f, 0.06f, 0.05f, 0.6f);
        public static readonly Color Cream = new Color(1f, 0.97f, 0.9f);

        public static Sprite PanelSprite, ButtonSprite, SquareSprite, FrameSprite, ArrowSprite, CoinSprite;
        public static TMP_FontAsset Font;

        public static void LoadTheme()
        {
            PanelSprite = LoadSprite(Sheet, "ALL UI ASSETS on one sheet_477");
            SquareSprite = LoadSprite(Sheet, "ALL UI ASSETS on one sheet_37");
            FrameSprite = LoadSprite(Sheet, "ALL UI ASSETS on one sheet_42");
            ArrowSprite = LoadSprite(Sheet, "ALL UI ASSETS on one sheet_516");
            ButtonSprite = LoadSprite(BigButton, "UI Big Play Button_1");
            CoinSprite = LoadSprite(Coins, "coins_0");
            Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (Font == null) Font = TMP_Settings.defaultFontAsset;
        }

        public static Sprite LoadSprite(string path, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == name);

        /// <summary>Sprite de una hoja en cuadrícula, por columna y fila contadas desde arriba a la izquierda.</summary>
        public static Sprite SpriteAtCell(string path, int col, int row, int cell = 32)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            if (sprites.Length == 0) return null;
            float texH = sprites[0].texture.height;
            var center = new Vector2(col * cell + cell * 0.5f, texH - (row * cell + cell * 0.5f));
            return sprites.FirstOrDefault(s => s.rect.Contains(center));
        }

        // ---------- Objetos base ----------

        public static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform RT(Component c) => (RectTransform)c.transform;
        public static RectTransform RT(GameObject g) => (RectTransform)g.transform;

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Canvas MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color? color = null, bool sliced = true)
        {
            var go = Node(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            if (sprite != null && sliced && sprite.border != Vector4.zero)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            else
            {
                img.preserveAspect = sprite != null && !sliced;
            }
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var img = Img(name, parent, PanelSprite);
            img.raycastTarget = true;
            Place(img.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, size);
            return img;
        }

        /// <summary>Fondo oscuro a pantalla completa que bloquea los clics al juego.</summary>
        public static Image Overlay(Transform parent)
        {
            var img = Img("Fondo", parent, null, Dim);
            img.raycastTarget = true;
            Stretch(img.rectTransform);
            return img;
        }

        public static TextMeshProUGUI Txt(string name, Transform parent, string text, float size,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, Color? color = null, float minAutoSize = 0f)
        {
            var go = Node(name, parent);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? TextBrown;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            if (minAutoSize > 0f)
            {
                t.enableAutoSizing = true;
                t.fontSizeMax = size;
                t.fontSizeMin = minAutoSize;
            }
            return t;
        }

        public static Button Btn(string name, Transform parent, string label, float fontSize, out TextMeshProUGUI labelText, Sprite sprite = null)
        {
            var img = Img(name, parent, sprite ?? ButtonSprite);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.93f, 0.8f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.62f);
            colors.selectedColor = new Color(1f, 0.95f, 0.85f);
            colors.disabledColor = new Color(0.75f, 0.72f, 0.7f, 0.7f);
            btn.colors = colors;
            labelText = Txt("Texto", img.transform, label, fontSize, TextAlignmentOptions.Center, TextDark, fontSize * 0.6f);
            Stretch(labelText.rectTransform, 12, 4, 12, 4);
            return btn;
        }

        public static Button Btn(string name, Transform parent, string label, float fontSize, Vector2 anchor, Vector2 pos, Vector2 size, out TextMeshProUGUI labelText)
        {
            var b = Btn(name, parent, label, fontSize, out labelText);
            Place(RT(b), anchor, new Vector2(0.5f, 0.5f), pos, size);
            return b;
        }

        public static Slider MakeSlider(string name, Transform parent)
        {
            var root = Node(name, parent);
            var slider = root.AddComponent<Slider>();
            var bg = Img("Fondo", root.transform, PanelSprite, new Color(0.8f, 0.68f, 0.55f));
            Stretch(bg.rectTransform, 0, 14, 0, 14);
            var fillArea = Node("Relleno", root.transform);
            Stretch(RT(fillArea), 10, 18, 10, 18);
            var fill = Img("Barra", fillArea.transform, null, new Color(0.47f, 0.66f, 0.38f));
            Stretch(fill.rectTransform);
            var handleArea = Node("Area", root.transform);
            Stretch(RT(handleArea), 18, 0, 18, 0);
            var handle = Img("Tirador", handleArea.transform, SquareSprite);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(44, 0);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 0.8f;
            return slider;
        }

        public static T Layout<T>(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool controlW = true, bool controlH = true) where T : HorizontalOrVerticalLayoutGroup
        {
            var l = go.AddComponent<T>();
            l.spacing = spacing;
            l.padding = padding ?? new RectOffset();
            l.childAlignment = align;
            l.childControlWidth = controlW;
            l.childControlHeight = controlH;
            l.childForceExpandWidth = controlW;
            l.childForceExpandHeight = false;
            return l;
        }

        public static LayoutElement Pref(Component c, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            if (!c.TryGetComponent(out LayoutElement le)) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            return le;
        }

        // ---------- Asignación de campos serializados ----------

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[UIKit] Campo '{field}' no encontrado en {target.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[UIKit] Campo '{field}' no encontrado en {target.GetType().Name}"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

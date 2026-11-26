using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static PartidaDoble.EditorTools.UIKit;

namespace PartidaDoble.EditorTools
{
    /// <summary>
    /// Añade las dinámicas adicionales (recolección, empujar, puntería, topos, ruleta, cartas
    /// revueltas, memoria y laberinto) a la interfaz y a los sistemas que ya existen en la escena,
    /// sin reconstruir el resto. Se puede ejecutar varias veces: reemplaza solo lo que crea.
    /// </summary>
    public static class PartidaDobleDynamicsBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private const string SpritesFolder = "Assets/PartidaDoble/Sprites";
        private const string ItemsSheet = "Assets/Sprout Lands - Sprites - premium pack/Objects/Items/items-spritesheet.png";

        private static readonly string[] PanelNames =
            { "Punteria", "Topos", "Ruleta", "CartasRevueltas", "Memoria", "Laberinto", "DinamicaLeyenda" };

        private static readonly System.Type[] DynamicTypes =
        {
            typeof(RecoleccionDynamic), typeof(EmpujarDynamic), typeof(PunteriaDynamic), typeof(TopoDynamic),
            typeof(RuletaDynamic), typeof(VasosDynamic), typeof(MemoriaDynamic), typeof(LaberintoDynamic)
        };

        [MenuItem("Partida Doble/6. Añadir dinámicas adicionales (sin reconstruir la interfaz)", priority = 6)]
        public static void AddToOpenScene()
        {
            var ui = FindRoot("PD_UI");
            var sys = FindRoot("PD_Sistemas");
            if (ui == null || sys == null)
            {
                Debug.LogError("[Partida Doble] No se encontró PD_UI o PD_Sistemas en la escena abierta. Ejecuta primero el paso 2.");
                return;
            }
            Build(ui.transform, sys);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Partida Doble] Dinámicas adicionales añadidas.");
        }

        private static GameObject FindRoot(string name) =>
            EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

        /// <summary>Crea (o recrea) los paneles y componentes de las dinámicas adicionales.</summary>
        public static void Build(Transform ui, GameObject sys)
        {
            LoadTheme();
            EnsureShapeSprites(out var circle, out var triangle);

            // Limpieza de una ejecución anterior.
            foreach (var n in PanelNames)
            {
                var old = ui.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            foreach (var t in DynamicTypes)
                foreach (var c in sys.GetComponents(t)) Object.DestroyImmediate(c);

            var cm = sys.GetComponent<ChallengeManager>();
            var hud = ui.GetComponentInChildren<DynamicHUDView>(true);
            var prompt = ui.GetComponentInChildren<DynamicPromptView>(true);
            var anyWorld = sys.GetComponent<ChaseDynamic>();
            Object indicator = anyWorld != null ? GetRef(anyWorld, "indicatorPrefab")
                : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/EntryBoatBox.prefab");

            // ---- Leyenda (debajo de la barra de la dinámica) ----
            var legend = BuildLegend(ui, circle);
            if (hud != null) legend.transform.SetSiblingIndex(hud.transform.GetSiblingIndex() + 1);

            // ---- Minijuegos en pantalla, justo después de la clasificación ----
            var anchor = ui.Find("Clasificacion");
            int index = anchor != null ? anchor.GetSiblingIndex() + 1 : ui.childCount;

            var punteria = sys.AddComponent<PunteriaDynamic>();
            Insert(BuildPunteria(ui, punteria), ref index);
            var topos = sys.AddComponent<TopoDynamic>();
            Insert(BuildTopos(ui, topos), ref index);
            var ruleta = sys.AddComponent<RuletaDynamic>();
            Insert(BuildRuleta(ui, ruleta, circle, triangle), ref index);
            var vasos = sys.AddComponent<VasosDynamic>();
            Insert(BuildVasos(ui, vasos), ref index);
            var memoria = sys.AddComponent<MemoriaDynamic>();
            Insert(BuildMemoria(ui, memoria), ref index);
            var laberinto = sys.AddComponent<LaberintoDynamic>();
            Insert(BuildLaberinto(ui, laberinto, circle), ref index);

            // ---- Dinámicas en el mapa ----
            var recoleccion = sys.AddComponent<RecoleccionDynamic>();
            Set(recoleccion, "prompt", prompt);
            Set(recoleccion, "hud", hud);
            Set(recoleccion, "indicatorPrefab", indicator);
            Set(recoleccion, "legend", legend);
            SetArray(recoleccion, "itemSprites", new Object[]
            {
                SpriteAtCell(ItemsSheet, 2, 6, 16), SpriteAtCell(ItemsSheet, 2, 7, 16),
                SpriteAtCell(ItemsSheet, 2, 11, 16), SpriteAtCell(ItemsSheet, 2, 12, 16)
            });

            var empujar = sys.AddComponent<EmpujarDynamic>();
            Set(empujar, "prompt", prompt);
            Set(empujar, "hud", hud);
            Set(empujar, "indicatorPrefab", indicator);
            Set(empujar, "legend", legend);
            Set(empujar, "crateSprite", LoadSprite("Assets/Sprout Lands - Sprites - premium pack/Tilesets/Building parts/Chest.png", "Chest_0"));
            Set(empujar, "zoneSprite", LoadSprite("Assets/Sprout Lands - Sprites - premium pack/Objects/Piknik blanket.png", "Piknik blanket_0"));
            Set(empujar, "font", UIKit.Font);

            // ---- Registro en el gestor de retos ----
            if (cm != null)
            {
                var so = new SerializedObject(cm);
                var p = so.FindProperty("dynamics");
                var list = new List<Object>();
                for (int i = 0; i < p.arraySize; i++)
                {
                    var o = p.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (o != null && !list.Contains(o)) list.Add(o);
                }
                list.AddRange(new Object[] { recoleccion, empujar, punteria, topos, ruleta, vasos, memoria, laberinto });
                SetArray(cm, "dynamics", list.ToArray());
            }
        }

        private static void Insert(GameObject go, ref int index)
        {
            go.transform.SetSiblingIndex(Mathf.Min(index, go.transform.parent.childCount - 1));
            index = go.transform.GetSiblingIndex() + 1;
        }

        private static Object GetRef(Object target, string field)
        {
            var p = new SerializedObject(target).FindProperty(field);
            return p != null ? p.objectReferenceValue : null;
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) return;
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ Comunes

        /// <summary>Marco común (situación, pregunta, temporizador) más un área de juego y un texto de estado.</summary>
        private static Image Frame(Transform ui, string name, string title, ScreenDynamic dyn, out GameObject go, out Image area,
            Color? areaColor = null, bool mask = false)
        {
            var panel = PartidaDobleUIBuilder.MinigameFrame(name, ui, title, out go, out var situation, out var question, out var timerRoot, out var timerText);
            var status = Txt("Estado", panel.transform, "", 26, TextAlignmentOptions.Center, new Color(0.36f, 0.2f, 0.15f), 16);
            Place(status.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -292), new Vector2(1300, 44));
            status.fontStyle = FontStyles.Bold;

            area = Img("Area", panel.transform, null, areaColor ?? new Color(0.62f, 0.83f, 0.8f));
            Place(area.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1480, 620));
            if (mask) area.gameObject.AddComponent<RectMask2D>();

            Set(dyn, "root", go);
            Set(dyn, "situationText", situation);
            Set(dyn, "questionText", question);
            Set(dyn, "timerRoot", timerRoot);
            Set(dyn, "timerText", timerText);
            Set(dyn, "statusText", status);
            go.SetActive(false);
            return panel;
        }

        private static Button OptionButton(string name, Transform parent, float fontSize, Vector2 pos, Vector2 size, out TextMeshProUGUI label,
            bool tint = true)
        {
            var b = Btn(name, parent, "", fontSize, out label, PanelSprite);
            Place(RT(b), Center, Center, pos, size);
            Stretch(label.rectTransform, 22, 12, 22, 12);
            if (!tint) b.transition = Selectable.Transition.None;
            return b;
        }

        // ------------------------------------------------------------ Leyenda

        private static DynamicLegendView BuildLegend(Transform ui, Sprite circle)
        {
            var panel = Img("DinamicaLeyenda", ui, PanelSprite);
            panel.raycastTarget = false;
            Place(panel.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -20), new Vector2(560, 560));
            var view = panel.gameObject.AddComponent<DynamicLegendView>();
            var title = Txt("Titulo", panel.transform, "", 30, TextAlignmentOptions.Center, TextDark, 20);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(500, 50));
            title.fontStyle = FontStyles.Bold;

            var rows = new Object[4];
            var icons = new Object[4];
            var texts = new Object[4];
            var counters = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Img($"Fila{(char)('A' + i)}", panel.transform, null, new Color(1f, 0.97f, 0.9f, 0.6f));
                Place(row.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -86 - i * 114), new Vector2(510, 104));
                var icon = Img("Icono", row.transform, circle, Color.white, false);
                Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(72, 72));
                var text = Txt("Texto", row.transform, "", 24, TextAlignmentOptions.MidlineLeft, TextDark, 14);
                Stretch(text.rectTransform, 96, 6, 92, 6);
                var counter = Txt("Contador", row.transform, "", 26, TextAlignmentOptions.MidlineRight, TextBrown, 16);
                Place(counter.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(84, 60));
                rows[i] = row.gameObject;
                icons[i] = icon;
                texts[i] = text;
                counters[i] = counter;
            }
            Set(view, "titleText", title);
            SetArray(view, "rows", rows);
            SetArray(view, "icons", icons);
            SetArray(view, "texts", texts);
            SetArray(view, "counters", counters);
            panel.gameObject.SetActive(false);
            return view;
        }

        // ------------------------------------------------------------ Puntería

        private static GameObject BuildPunteria(Transform ui, PunteriaDynamic dyn)
        {
            Frame(ui, "Punteria", "Puntería", dyn, out var go, out var area, new Color(0.7f, 0.85f, 0.95f), true);
            var targets = new Object[4];
            var labels = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                // Carriles de fondo
                var lane = Img($"Carril{i}", area.transform, null, new Color(1f, 1f, 1f, i % 2 == 0 ? 0.18f : 0.08f));
                Place(lane.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -i * 155), new Vector2(1480, 155));
            }
            for (int i = 0; i < 4; i++)
            {
                var b = OptionButton($"Diana{(char)('A' + i)}", area.transform, 26, Vector2.zero, new Vector2(400, 110), out var label);
                targets[i] = b;
                labels[i] = label;
            }
            SetArray(dyn, "targets", targets);
            SetArray(dyn, "labels", labels);
            Set(dyn, "area", area.rectTransform);
            return go;
        }

        // ------------------------------------------------------------ Topos

        private static GameObject BuildTopos(Transform ui, TopoDynamic dyn)
        {
            Frame(ui, "Topos", "Atrapa la respuesta", dyn, out var go, out var area, new Color(0.62f, 0.8f, 0.48f));
            var moles = new Object[6];
            var labels = new Object[6];
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                var pos = new Vector2(-480 + col * 480, 145 - row * 300);
                var hole = Img($"Madriguera{i + 1}", area.transform, null, new Color(0.43f, 0.3f, 0.2f));
                Place(hole.rectTransform, Center, Center, pos, new Vector2(440, 230));
                hole.gameObject.AddComponent<RectMask2D>();
                var inner = Img("Fondo", hole.transform, null, new Color(0.3f, 0.2f, 0.13f));
                Stretch(inner.rectTransform, 10, 10, 10, 10);
                var b = OptionButton("Respuesta", hole.transform, 26, Vector2.zero, new Vector2(400, 120), out var label);
                moles[i] = b;
                labels[i] = label;
                var mound = Img("Tierra", area.transform, null, new Color(0.55f, 0.4f, 0.26f));
                Place(mound.rectTransform, Center, Center, pos + new Vector2(0, -122), new Vector2(470, 22));
            }
            SetArray(dyn, "moles", moles);
            SetArray(dyn, "labels", labels);
            return go;
        }

        // ------------------------------------------------------------ Ruleta

        private static GameObject BuildRuleta(Transform ui, RuletaDynamic dyn, Sprite circle, Sprite triangle)
        {
            Frame(ui, "Ruleta", "La ruleta", dyn, out var go, out var area, new Color(0.95f, 0.88f, 0.75f));
            var wheelPos = new Vector2(-380, 40);
            var rim = Img("Borde", area.transform, circle, new Color(0.42f, 0.26f, 0.2f), false);
            Place(rim.rectTransform, Center, Center, wheelPos, new Vector2(480, 480));

            var wheel = Node("Rueda", area.transform);
            Place(RT(wheel), Center, Center, wheelPos, new Vector2(450, 450));
            var segments = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var seg = Img($"Segmento{(char)('A' + i)}", wheel.transform, circle, Color.white, false);
                seg.preserveAspect = false;
                Stretch(seg.rectTransform);
                seg.type = Image.Type.Filled;
                seg.fillMethod = Image.FillMethod.Radial360;
                seg.fillOrigin = (int)Image.Origin360.Top;
                seg.fillClockwise = true;
                seg.fillAmount = 0.25f;
                seg.rectTransform.localEulerAngles = new Vector3(0, 0, -90f * i);
                segments[i] = seg;
            }
            for (int i = 0; i < 4; i++)
            {
                float a = (90f * i + 45f) * Mathf.Deg2Rad;
                var letter = Txt($"Letra{(char)('A' + i)}", wheel.transform, ((char)('A' + i)).ToString(), 64, TextAlignmentOptions.Center, TextDark);
                Place(letter.rectTransform, Center, Center, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 135f, new Vector2(100, 100));
                letter.fontStyle = FontStyles.Bold;
            }
            var hub = Img("Centro", area.transform, circle, new Color(0.42f, 0.26f, 0.2f), false);
            Place(hub.rectTransform, Center, Center, wheelPos, new Vector2(60, 60));
            var pointer = Img("Flecha", area.transform, triangle, new Color(0.75f, 0.2f, 0.2f), false);
            Place(pointer.rectTransform, Center, Center, wheelPos + new Vector2(0, 250), new Vector2(64, 64));

            var stop = Btn("Detener", area.transform, "¡Detener!  (Espacio)", 30, out _);
            Place(RT(stop), Center, Center, new Vector2(-380, -265), new Vector2(380, 74));

            var swatches = new Object[4];
            var texts = new Object[4];
            var backs = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Img($"Opcion{(char)('A' + i)}", area.transform, PanelSprite, Color.white);
                Place(row.rectTransform, Center, Center, new Vector2(330, 210 - i * 140), new Vector2(720, 124));
                var sw = Img("Color", row.transform, circle, Color.white, false);
                Place(sw.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(80, 80));
                var letter = Txt("Letra", sw.transform, ((char)('A' + i)).ToString(), 40, TextAlignmentOptions.Center, TextDark);
                Stretch(letter.rectTransform);
                letter.fontStyle = FontStyles.Bold;
                var text = Txt("Texto", row.transform, "", 26, TextAlignmentOptions.MidlineLeft, TextDark, 15);
                Stretch(text.rectTransform, 116, 10, 24, 10);
                swatches[i] = sw;
                texts[i] = text;
                backs[i] = row;
            }
            Set(dyn, "wheel", RT(wheel));
            SetArray(dyn, "segments", segments);
            SetArray(dyn, "legendSwatches", swatches);
            SetArray(dyn, "legendTexts", texts);
            SetArray(dyn, "legendBackgrounds", backs);
            Set(dyn, "stopButton", stop);
            return go;
        }

        // ------------------------------------------------------------ Cartas revueltas

        private static GameObject BuildVasos(Transform ui, VasosDynamic dyn)
        {
            Frame(ui, "CartasRevueltas", "Cartas revueltas", dyn, out var go, out var area, new Color(0.45f, 0.65f, 0.5f));
            var cards = new Object[4];
            var labels = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var b = OptionButton($"Carta{i + 1}", area.transform, 30, new Vector2(-540 + i * 360, -30), new Vector2(310, 400), out var label, false);
                Stretch(label.rectTransform, 26, 26, 26, 26);
                cards[i] = b;
                labels[i] = label;
            }
            SetArray(dyn, "cards", cards);
            SetArray(dyn, "labels", labels);
            return go;
        }

        // ------------------------------------------------------------ Memoria

        private static GameObject BuildMemoria(Transform ui, MemoriaDynamic dyn)
        {
            Frame(ui, "Memoria", "Memoria", dyn, out var go, out var area, new Color(0.55f, 0.7f, 0.85f));
            var cards = new Object[8];
            var labels = new Object[8];
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4, row = i / 4;
                var b = OptionButton($"Carta{i + 1}", area.transform, 26, new Vector2(-540 + col * 360, 150 - row * 300), new Vector2(330, 275), out var label);
                Stretch(label.rectTransform, 24, 20, 24, 20);
                cards[i] = b;
                labels[i] = label;
            }
            SetArray(dyn, "cards", cards);
            SetArray(dyn, "labels", labels);
            return go;
        }

        // ------------------------------------------------------------ Laberinto

        private static GameObject BuildLaberinto(Transform ui, LaberintoDynamic dyn, Sprite circle)
        {
            Frame(ui, "Laberinto", "El laberinto", dyn, out var go, out var area, new Color(0.9f, 0.84f, 0.7f));
            var boardImg = Img("Tablero", area.transform, null, new Color(1f, 0.97f, 0.88f));
            Place(boardImg.rectTransform, Center, Center, Vector2.zero, new Vector2(780, 420));
            boardImg.raycastTarget = true;
            var input = boardImg.gameObject.AddComponent<MazeBoard>();

            var wall = Img("Pared", boardImg.transform, null, new Color(0.42f, 0.26f, 0.2f));
            wall.gameObject.SetActive(false);

            var markers = new Object[4];
            var panels = new Object[4];
            var labels = new Object[4];
            Vector2[] panelPos = { new Vector2(-575, 160), new Vector2(575, 160), new Vector2(-575, -160), new Vector2(575, -160) };
            for (int i = 0; i < 4; i++)
            {
                var m = Img($"Salida{(char)('A' + i)}", boardImg.transform, null, Color.white);
                Place(m.rectTransform, Center, Center, Vector2.zero, new Vector2(50, 50));
                var letter = Txt("Letra", m.transform, ((char)('A' + i)).ToString(), 34, TextAlignmentOptions.Center, TextDark);
                Stretch(letter.rectTransform);
                letter.fontStyle = FontStyles.Bold;
                markers[i] = m;

                var p = Img($"Respuesta{(char)('A' + i)}", area.transform, PanelSprite, Color.white);
                Place(p.rectTransform, Center, Center, panelPos[i], new Vector2(330, 200));
                var head = Txt("Letra", p.transform, $"Salida {(char)('A' + i)}", 26, TextAlignmentOptions.Center, TextDark);
                Place(head.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(300, 36));
                head.fontStyle = FontStyles.Bold;
                var text = Txt("Texto", p.transform, "", 24, TextAlignmentOptions.Center, TextDark, 14);
                Stretch(text.rectTransform, 18, 14, 18, 52);
                panels[i] = p;
                labels[i] = text;
            }

            var token = Img("Ficha", boardImg.transform, circle, new Color(0.75f, 0.25f, 0.25f), false);
            Place(token.rectTransform, Center, Center, Vector2.zero, new Vector2(36, 36));

            var help = Txt("Ayuda", area.transform, "Flechas / WASD  o  clic en una casilla", 22, TextAlignmentOptions.Center, TextBrown, 14);
            Place(help.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(700, 32));

            Set(dyn, "board", boardImg.rectTransform);
            Set(dyn, "boardInput", input);
            Set(dyn, "wallTemplate", wall);
            Set(dyn, "token", token.rectTransform);
            SetArray(dyn, "exitMarkers", markers);
            SetArray(dyn, "exitPanels", panels);
            SetArray(dyn, "exitLabels", labels);
            return go;
        }

        // ------------------------------------------------------------ Sprites de formas

        private static void EnsureShapeSprites(out Sprite circle, out Sprite triangle)
        {
            if (!AssetDatabase.IsValidFolder(SpritesFolder))
                AssetDatabase.CreateFolder("Assets/PartidaDoble", "Sprites");
            circle = EnsureSprite(SpritesFolder + "/Circulo.png", (x, y, s) =>
            {
                float r = s * 0.5f, dx = x + 0.5f - r, dy = y + 0.5f - r;
                return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
            });
            triangle = EnsureSprite(SpritesFolder + "/TrianguloAbajo.png", (x, y, s) =>
            {
                // Triángulo que apunta hacia abajo.
                float v = (y + 0.5f) / s;           // 0 abajo, 1 arriba
                float half = v * 0.5f;              // ancho a esa altura
                float u = Mathf.Abs((x + 0.5f) / s - 0.5f);
                return Mathf.Clamp01((half - u) * s);
            });
        }

        private static Sprite EnsureSprite(string path, System.Func<int, int, int, float> alpha)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha(x, y, size) * 255));
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

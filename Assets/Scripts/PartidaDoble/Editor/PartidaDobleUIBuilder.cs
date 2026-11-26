using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static PartidaDoble.EditorTools.UIKit;

namespace PartidaDoble.EditorTools
{
    /// <summary>Construye la interfaz del juego y del menú principal. Se puede ejecutar varias veces.</summary>
    public static class PartidaDobleUIBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        // =====================================================================
        //  ESCENA DEL JUEGO
        // =====================================================================

        [MenuItem("Partida Doble/2. Construir interfaz del juego (escena abierta)", priority = 2)]
        public static void BuildGameUI()
        {
            LoadTheme();
            DestroyIfExists("PD_UI");
            DestroyIfExists("PD_Sistemas");
            EnsureEventSystem();

            var canvas = MakeCanvas("PD_UI", null, 50);
            var root = canvas.transform;

            var hud = BuildHUD(root);
            BuildGuide(root, RT(canvas));
            var dialogue = BuildDialogue(root);
            // Las dinámicas van debajo de la pausa y de los paneles de confirmación.
            var dynHud = BuildDynamicHud(root);
            var dynPrompt = BuildDynamicPrompt(root);
            var rainRefs = BuildRain(root);
            var sortRefs = BuildSort(root);
            var challenge = BuildChallenge(root);
            var shop = BuildShop(root);
            var badges = BuildBadges(root);
            var pause = BuildPause(root, out var pauseComp);
            var tutorial = BuildTutorial(root);
            var settings = BuildSettings(root);
            var confirm = BuildConfirm(root);
            BuildToasts(root);

            Set(pauseComp, "settings", settings);
            Set(pauseComp, "tutorial", tutorial);
            Set(pauseComp, "confirm", confirm);

            // ----- Sistemas -----
            var sys = new GameObject("PD_Sistemas");
            var gm = sys.AddComponent<GameManager>();
            Set(gm, "shopPanel", shop);
            Set(gm, "badgesPanel", badges);
            Set(gm, "tutorialView", tutorial);
            Set(gm, "pauseView", pauseComp);

            var progress = sys.AddComponent<ProgressManager>();
            var player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            if (player != null) Set(progress, "player", player);
            var boat = Object.FindAnyObjectByType<Boat>(FindObjectsInactive.Include);
            if (boat != null) Set(progress, "boat", boat.transform);

            sys.AddComponent<BadgeManager>();
            sys.AddComponent<ShopManager>();
            var cm = sys.AddComponent<ChallengeManager>();
            Set(cm, "view", challenge);
            Set(cm, "dynamicHud", dynHud);

            // Dinámicas de los retos
            var indicator = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/EntryBoatBox.prefab");
            var chase = sys.AddComponent<ChaseDynamic>();
            Set(chase, "prompt", dynPrompt);
            Set(chase, "hud", dynHud);
            Set(chase, "indicatorPrefab", indicator);
            Set(chase, "runnerController", AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/Animals/Chicken/chicken blue_64.controller"));
            Set(chase, "runnerSprite", SpriteAtCell("Assets/Sprout Lands - Sprites - premium pack/Animals/Chicken/chicken blue.png", 0, 0, 16));
            // Presentación: cofre que se abre (fila superior de la hoja, de cerrado a abierto) y polvo
            SetArray(chase, "chestFrames", ChestOpeningFrames());
            Set(chase, "puffSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/PartidaDoble/Sprites/Circulo.png"));

            var search = sys.AddComponent<SearchDynamic>();
            Set(search, "prompt", dynPrompt);
            Set(search, "hud", dynHud);
            Set(search, "indicatorPrefab", indicator);
            Set(search, "itemSprite", SpriteAtCell("Assets/Sprout Lands - Sprites - premium pack/Objects/Items/items-spritesheet.png", 0, 0, 16));

            var rain = sys.AddComponent<RainDynamic>();
            foreach (var kv in rainRefs) Set(rain, kv.Key, kv.Value);
            var sort = sys.AddComponent<SortDynamic>();
            foreach (var kv in sortRefs)
            {
                if (kv.Value is Object[] arr) SetArray(sort, kv.Key, arr);
                else Set(sort, kv.Key, (Object)kv.Value);
            }
            SetArray(cm, "dynamics", new Object[] { chase, search, rain, sort });
            // Dinámicas adicionales (recolección, empujar, puntería, topos, ruleta, cartas, memoria, laberinto)
            PartidaDobleDynamicsBuilder.Build(root, sys);
            var dm = sys.AddComponent<DialogueManager>();
            Set(dm, "view", dialogue);
            sys.AddComponent<StoryDirector>();

            dialogue.gameObject.SetActive(false);
            challenge.gameObject.SetActive(false);
            shop.gameObject.SetActive(false);
            badges.gameObject.SetActive(false);
            tutorial.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);
            dynHud.gameObject.SetActive(false);
            dynPrompt.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Partida Doble] Interfaz del juego construida.");
        }

        /// <summary>Cuadros del cofre abriéndose (fila superior de Chest.png, de izquierda a derecha).</summary>
        public static Object[] ChestOpeningFrames()
        {
            const string path = "Assets/Sprout Lands - Sprites - premium pack/Tilesets/Building parts/Chest.png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
            if (sprites.Count == 0) return new Object[0];
            float top = sprites.Max(s => s.rect.y);
            return sprites.Where(s => Mathf.Abs(s.rect.y - top) < 1f).OrderBy(s => s.rect.x).Cast<Object>().ToArray();
        }

        private static void DestroyIfExists(string name)
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && go.name == name && go.transform.parent == null) Object.DestroyImmediate(go);
        }

        private static void EnsureEventSystem()
        {
            var es = Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (es == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                return;
            }
            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null) Object.DestroyImmediate(old);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        // ---------------------------------------------------------------- HUD
        private static HUDController BuildHUD(Transform root)
        {
            var hudGo = Node("HUD", root);
            Stretch(RT(hudGo));
            var hud = hudGo.AddComponent<HUDController>();

            // Retrato con el emoticono equipado
            var frame = Img("Retrato", hudGo.transform, SquareSprite);
            Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(150, 150));
            var avatar = Img("Avatar", frame.transform, null, Color.white, false);
            Stretch(avatar.rectTransform, 18, 18, 18, 18);
            var bunny = LoadSprite(UIPack + "UI Sprites/Dialouge UI/Emotes/Teemo premium emote animations sprite sheet-export.png",
                "Teemo premium emote animations sprite sheet-export_21");
            avatar.sprite = bunny;

            var progress = Img("Progreso", hudGo.transform, PanelSprite);
            Place(progress.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(186, -28), new Vector2(380, 70));
            var progressText = Txt("Texto", progress.transform, "PROGRESO: 0%", 34, TextAlignmentOptions.MidlineLeft, TextDark, 22);
            Stretch(progressText.rectTransform, 22, 4, 16, 4);

            var points = Img("Puntos", hudGo.transform, PanelSprite);
            Place(points.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(186, -108), new Vector2(240, 62));
            var coin = Img("Moneda", points.transform, CoinSprite, Color.white, false);
            Place(coin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(40, 40));
            var pointsText = Txt("Texto", points.transform, "0", 34, TextAlignmentOptions.MidlineLeft, TextDark, 20);
            Stretch(pointsText.rectTransform, 66, 4, 12, 4);

            // Misiones
            var missionsBtn = Btn("Misiones", hudGo.transform, "MISIONES", 32, out _);
            Place(RT(missionsBtn), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -28), new Vector2(300, 70));
            var arrow = Img("Flecha", missionsBtn.transform, ArrowSprite, Color.white, false);
            Place(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(48, 48));
            var missionsPanel = Panel("PanelMisiones", hudGo.transform, new Vector2(1, 1), Vector2.zero, new Vector2(560, 250));
            missionsPanel.rectTransform.pivot = new Vector2(1, 1);
            missionsPanel.rectTransform.anchoredPosition = new Vector2(-24, -106);
            var missionsText = Txt("Texto", missionsPanel.transform, "", 28, TextAlignmentOptions.TopLeft, TextDark, 18);
            Stretch(missionsText.rectTransform, 24, 18, 20, 18);

            // Botones de acceso
            var shopBtn = Btn("BotonTienda", hudGo.transform, "Tienda (T)", 28, out _);
            Place(RT(shopBtn), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 184), new Vector2(260, 66));
            var badgesBtn = Btn("BotonInsignias", hudGo.transform, "Insignias (I)", 28, out _);
            Place(RT(badgesBtn), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 106), new Vector2(260, 66));
            var pauseBtn = Btn("BotonPausa", hudGo.transform, "Pausa (Esc)", 28, out _);
            Place(RT(pauseBtn), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 28), new Vector2(260, 66));

            // Indicador de guardado
            var save = Img("IndicadorGuardado", hudGo.transform, PanelSprite);
            // Arriba al centro. No coincide con la guía de navegación: los guardados ocurren en tierra o con un panel abierto.
            Place(save.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(420, 62));
            var saveGroup = save.gameObject.AddComponent<CanvasGroup>();
            saveGroup.blocksRaycasts = false;
            saveGroup.interactable = false;
            var saveIcon = Img("Icono", save.transform, SpriteAtCell(EmojiSheet, 0, 8), Color.white, false);
            Place(saveIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(40, 40));
            var saveText = Txt("Texto", save.transform, "Partida guardada", 28, TextAlignmentOptions.MidlineLeft, TextDark, 18);
            Stretch(saveText.rectTransform, 62, 4, 12, 4);

            Set(hud, "progressText", progressText);
            Set(hud, "pointsText", pointsText);
            Set(hud, "avatar", avatar);
            Set(hud, "defaultAvatar", bunny);
            Set(hud, "saveIndicator", saveGroup);
            Set(hud, "shopButton", shopBtn);
            Set(hud, "badgesButton", badgesBtn);
            Set(hud, "pauseButton", pauseBtn);
            Set(hud, "missionsButton", missionsBtn);
            Set(hud, "missionsPanel", missionsPanel.gameObject);
            Set(hud, "missionsText", missionsText);
            return hud;
        }

        // ------------------------------------------------- Guía de navegación
        private static void BuildGuide(Transform root, RectTransform canvasRect)
        {
            // Panel fijo en la parte superior central, entre el progreso y las misiones.
            var go = Node("GuiaNavegacion", root);
            Stretch(RT(go));
            var guide = go.AddComponent<NavigationGuide>();

            var panel = Img("Panel", go.transform, PanelSprite);
            Place(panel.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(640, 104));

            var frame = Img("MarcoFlecha", panel.transform, SquareSprite);
            Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(84, 84));
            // Flecha con cola del pack de íconos (apunta a la izquierda; solo gira sobre su eje).
            var arrowSprite = SpriteAtCell(UIPack + "UI Sprites/Icons/All Icons.png", 15, 8, 16);
            var arrow = Img("Flecha", frame.transform, arrowSprite, Color.white, false);
            Place(arrow.rectTransform, Center, Center, Vector2.zero, new Vector2(64, 64));

            var text = Txt("Texto", panel.transform, "", 28, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(text.rectTransform, 112, 8, 20, 8);

            var boat = Object.FindAnyObjectByType<Boat>(FindObjectsInactive.Include);
            if (boat != null) Set(guide, "boat", boat);
            Set(guide, "panel", panel.gameObject);
            Set(guide, "arrowFrame", frame.gameObject);
            Set(guide, "arrow", arrow.rectTransform);
            Set(guide, "label", text);
        }

        // ----------------------------------------------------------- Diálogo
        private static DialogueView BuildDialogue(Transform root)
        {
            var box = Panel("Dialogo", root, new Vector2(0.5f, 0), Vector2.zero, new Vector2(1300, 300));
            box.rectTransform.pivot = new Vector2(0.5f, 0);
            box.rectTransform.anchoredPosition = new Vector2(0, 30);
            var view = box.gameObject.AddComponent<DialogueView>();

            var frame = Img("Marco", box.transform, FrameSprite, Color.white, false);
            Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(230, 230));
            var portrait = Img("Retrato", frame.transform, null, Color.white, false);
            Stretch(portrait.rectTransform, 34, 34, 34, 34);

            var plate = Img("Nombre", box.transform, ButtonSprite);
            Place(plate.rectTransform, new Vector2(0, 1), new Vector2(0, 0), new Vector2(280, -14), new Vector2(460, 64));
            var nameText = Txt("Texto", plate.transform, "Personaje", 30, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(nameText.rectTransform, 14, 4, 14, 4);

            var body = Txt("Texto", box.transform, "", 32, TextAlignmentOptions.TopLeft, TextDark, 22);
            Stretch(body.rectTransform, 290, 90, 110, 46);

            var close = Btn("Cerrar", box.transform, "X", 34, out _, SquareSprite);
            Place(RT(close), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -18), new Vector2(66, 66));

            var cont = Btn("Continuar", box.transform, "Continuar (Espacio)", 26, out _);
            Place(RT(cont), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(330, 62));

            var choice = Node("Opciones", box.transform);
            Place(RT(choice), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 20), new Vector2(560, 62));
            var accept = Btn("Aceptar", choice.transform, "Aceptar", 28, out var acceptLabel);
            Place(RT(accept), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(270, 62));
            var reject = Btn("Rechazar", choice.transform, "Rechazar", 28, out var rejectLabel);
            Place(RT(reject), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(270, 62));

            Set(view, "portrait", portrait);
            Set(view, "namePlate", plate.gameObject);
            Set(view, "nameText", nameText);
            Set(view, "bodyText", body);
            Set(view, "continueButton", cont);
            Set(view, "closeButton", close);
            Set(view, "choiceGroup", choice);
            Set(view, "acceptButton", accept);
            Set(view, "acceptLabel", acceptLabel);
            Set(view, "rejectButton", reject);
            Set(view, "rejectLabel", rejectLabel);
            return view;
        }

        // -------------------------------------------------------------- Reto
        private static ChallengeView BuildChallenge(Transform root)
        {
            var go = Node("Reto", root);
            Stretch(RT(go));
            var view = go.AddComponent<ChallengeView>();
            Overlay(go.transform);

            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1560, 990));
            Set(view, "contentPanel", panel.gameObject);

            var frame = Img("Marco", panel.transform, FrameSprite, Color.white, false);
            Place(frame.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -30), new Vector2(150, 150));
            var portrait = Img("Retrato", frame.transform, null, Color.white, false);
            Stretch(portrait.rectTransform, 22, 22, 22, 22);

            var npcName = Txt("Personaje", panel.transform, "Habitante", 38, TextAlignmentOptions.BottomLeft, TextDark, 24);
            Place(npcName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(210, -36), new Vector2(900, 60));
            var header = Txt("Isla", panel.transform, "", 28, TextAlignmentOptions.TopLeft, TextBrown, 18);
            Place(header.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(210, -100), new Vector2(900, 60));

            var timer = Img("Temporizador", panel.transform, ButtonSprite);
            Place(timer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -40), new Vector2(330, 72));
            var timerText = Txt("Texto", timer.transform, "Tiempo: 00:60", 32, TextAlignmentOptions.Center, TextDark, 20);
            Stretch(timerText.rectTransform, 10, 4, 10, 4);

            var situationBox = Img("Situacion", panel.transform, PanelSprite, new Color(1f, 0.96f, 0.88f));
            Place(situationBox.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(1480, 300));
            var situation = Txt("Texto", situationBox.transform, "", 30, TextAlignmentOptions.TopLeft, TextDark, 18);
            Stretch(situation.rectTransform, 28, 18, 28, 18);

            var question = Txt("Pregunta", panel.transform, "", 32, TextAlignmentOptions.MidlineLeft, new Color(0.36f, 0.2f, 0.15f), 20);
            Place(question.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -512), new Vector2(1460, 96));
            question.fontStyle = FontStyles.Bold;

            var options = Node("Opciones", panel.transform);
            Place(RT(options), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(1480, 350));
            var layout = Layout<VerticalLayoutGroup>(options, 14, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter);
            layout.childForceExpandHeight = true;

            var buttons = new Button[4];
            var labels = new TextMeshProUGUI[4];
            var bgs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var b = Btn($"Opcion{(char)('A' + i)}", options.transform, $"{(char)('A' + i)}. Opción", 30, out var label);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.fontSizeMin = 20;
                Stretch(label.rectTransform, 30, 6, 30, 6);
                Pref(b, -1, 76, 1, 1);
                buttons[i] = b;
                labels[i] = label;
                bgs[i] = b.GetComponent<Image>();
            }

            // Presentación previa a una dinámica: instrucciones y botón para comenzar.
            var briefing = Img("Instrucciones", panel.transform, PanelSprite, new Color(1f, 0.93f, 0.8f));
            Place(briefing.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(1480, 350));
            var briefingText = Txt("Texto", briefing.transform, "", 32, TextAlignmentOptions.Center, TextDark, 20);
            Stretch(briefingText.rectTransform, 50, 120, 50, 30);
            var startBtn = Btn("Comenzar", briefing.transform, "¡Comenzar!", 34, out _);
            Place(RT(startBtn), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(380, 78));
            briefing.gameObject.SetActive(false);

            // Letrero de retroalimentación (plantilla para el pool)
            var signLayer = Node("Letreros", go.transform);
            Stretch(RT(signLayer));
            var signGo = Node("LetreroRetroalimentacion", signLayer.transform);
            Stretch(RT(signGo));
            var sign = signGo.AddComponent<FeedbackSign>();
            var signDim = Img("Fondo", signGo.transform, null, new Color(0, 0, 0, 0.35f));
            signDim.raycastTarget = true;
            Stretch(signDim.rectTransform);
            var signPanel = Panel("Panel", signGo.transform, Center, Vector2.zero, new Vector2(1140, 560));
            var icon = Img("Icono", signPanel.transform, null, Color.white, false);
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(110, 110));
            var title = Txt("Titulo", signPanel.transform, "", 46, TextAlignmentOptions.Center, TextDark, 28);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(1040, 64));
            var signBody = Txt("Texto", signPanel.transform, "", 30, TextAlignmentOptions.Top, TextDark, 18);
            Stretch(signBody.rectTransform, 50, 120, 50, 220);
            var signBtn = Btn("Boton", signPanel.transform, "Continuar", 32, out var signLabel);
            Place(RT(signBtn), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(400, 74));

            Set(sign, "icon", icon);
            Set(sign, "correctIcon", SpriteAtCell(EmojiSheet, 0, 8));
            Set(sign, "incorrectIcon", SpriteAtCell(EmojiSheet, 3, 8));
            Set(sign, "titleText", title);
            Set(sign, "bodyText", signBody);
            Set(sign, "button", signBtn);
            Set(sign, "buttonLabel", signLabel);
            signGo.SetActive(false);

            Set(view, "portrait", portrait);
            Set(view, "npcNameText", npcName);
            Set(view, "headerText", header);
            Set(view, "situationText", situation);
            Set(view, "questionText", question);
            SetArray(view, "optionButtons", buttons);
            SetArray(view, "optionLabels", labels);
            SetArray(view, "optionBackgrounds", bgs);
            Set(view, "optionsRoot", options);
            Set(view, "briefingRoot", briefing.gameObject);
            Set(view, "briefingText", briefingText);
            Set(view, "startButton", startBtn);
            Set(view, "timerRoot", timer.gameObject);
            Set(view, "timerText", timerText);
            Set(view, "signParent", signLayer.transform);
            Set(view, "signTemplate", sign);
            return view;
        }

        // ------------------------------------------------------------ Tienda
        private static ShopView BuildShop(Transform root)
        {
            var go = Node("Tienda", root);
            Stretch(RT(go));
            var view = go.AddComponent<ShopView>();
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1300, 860));

            var title = Txt("Titulo", panel.transform, "Tienda de emoticonos", 48, TextAlignmentOptions.Center, TextDark, 30);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1000, 70));
            var pts = Txt("Puntos", panel.transform, "Tus puntos: 0", 32, TextAlignmentOptions.Center, TextBrown, 20);
            Place(pts.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1000, 50));
            var hint = Txt("Ayuda", panel.transform, "Muestra el emoticono equipado con la tecla Q.", 24, TextAlignmentOptions.Center, TextBrown, 16);
            Place(hint.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(1000, 40));

            var grid = Node("Cuadricula", panel.transform);
            Place(RT(grid), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(1180, 560));
            var gl = grid.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(370, 270);
            gl.spacing = new Vector2(35, 20);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            gl.childAlignment = TextAnchor.UpperCenter;

            var item = Img("Emoticono", grid.transform, PanelSprite, new Color(1f, 0.96f, 0.88f));
            var itemView = item.gameObject.AddComponent<ShopItemView>();
            var icon = Img("Icono", item.transform, null, Color.white, false);
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(96, 96));
            var name = Txt("Nombre", item.transform, "", 28, TextAlignmentOptions.Center, TextDark, 18);
            Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -116), new Vector2(340, 40));
            var cost = Txt("Costo", item.transform, "", 26, TextAlignmentOptions.Center, TextBrown, 16);
            Place(cost.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -156), new Vector2(340, 36));
            var buy = Btn("Accion", item.transform, "Comprar", 26, out var buyLabel);
            Place(RT(buy), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(240, 58));
            Set(itemView, "icon", icon);
            Set(itemView, "nameText", name);
            Set(itemView, "costText", cost);
            Set(itemView, "actionButton", buy);
            Set(itemView, "actionLabel", buyLabel);

            // Botón de regreso: misma posición que en el panel de insignias (corrección de usabilidad).
            var close = Btn("Regresar", panel.transform, "Regresar (Esc)", 28, out _);
            Place(RT(close), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(260, 64));

            Set(view, "pointsText", pts);
            Set(view, "grid", grid.transform);
            Set(view, "itemTemplate", itemView);
            Set(view, "closeButton", close);
            return view;
        }

        // --------------------------------------------------------- Insignias
        private static BadgesView BuildBadges(Transform root)
        {
            var go = Node("Insignias", root);
            Stretch(RT(go));
            var view = go.AddComponent<BadgesView>();
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1560, 900));

            var title = Txt("Titulo", panel.transform, "Insignias", 48, TextAlignmentOptions.Center, TextDark, 30);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(900, 70));
            var counter = Txt("Contador", panel.transform, "", 30, TextAlignmentOptions.Center, TextBrown, 18);
            Place(counter.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(900, 50));

            var grid = Node("Cuadricula", panel.transform);
            Place(RT(grid), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1480, 700));
            var gl = grid.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(350, 330);
            gl.spacing = new Vector2(26, 24);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 4;
            gl.childAlignment = TextAnchor.UpperCenter;

            var item = Img("Insignia", grid.transform, PanelSprite, new Color(1f, 0.96f, 0.88f));
            var group = item.gameObject.AddComponent<CanvasGroup>();
            var itemView = item.gameObject.AddComponent<BadgeItemView>();
            var icon = Img("Icono", item.transform, null, Color.white, false);
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(100, 100));
            var name = Txt("Nombre", item.transform, "", 28, TextAlignmentOptions.Center, TextDark, 16);
            Place(name.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -124), new Vector2(320, 72));
            var desc = Txt("Descripcion", item.transform, "", 23, TextAlignmentOptions.Top, TextBrown, 15);
            Stretch(desc.rectTransform, 18, 14, 18, 202);
            Set(itemView, "icon", icon);
            Set(itemView, "nameText", name);
            Set(itemView, "descriptionText", desc);
            Set(itemView, "group", group);

            var close = Btn("Regresar", panel.transform, "Regresar (Esc)", 28, out _);
            Place(RT(close), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -30), new Vector2(260, 64));

            Set(view, "counterText", counter);
            Set(view, "grid", grid.transform);
            Set(view, "itemTemplate", itemView);
            Set(view, "closeButton", close);
            return view;
        }

        // ------------------------------------------------------------- Pausa
        private static GameObject BuildPause(Transform root, out PauseView pause)
        {
            var go = Node("Pausa", root);
            Stretch(RT(go));
            pause = go.AddComponent<PauseView>();
            var r = Node("Contenido", go.transform);
            Stretch(RT(r));
            Overlay(r.transform);
            var panel = Panel("Panel", r.transform, Center, Vector2.zero, new Vector2(640, 800));
            var title = Txt("Titulo", panel.transform, "Pausa", 50, TextAlignmentOptions.Center, TextDark, 30);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(560, 70));

            var list = Node("Botones", panel.transform);
            Place(RT(list), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(500, 640));
            Layout<VerticalLayoutGroup>(list, 16, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter);

            Button Item(string n, string label)
            {
                var b = Btn(n, list.transform, label, 30, out _);
                Pref(b, -1, 80);
                return b;
            }

            var resume = Item("Continuar", "Continuar");
            var tutorial = Item("Tutorial", "Ver tutorial");
            var settings = Item("Configuracion", "Configuración");
            var abandon = Item("SalirReto", "Salir del reto");
            var menu = Item("Menu", "Menú principal");
            var quit = Item("Salir", "Salir del juego");

            Set(pause, "root", r);
            Set(pause, "resumeButton", resume);
            Set(pause, "tutorialButton", tutorial);
            Set(pause, "settingsButton", settings);
            Set(pause, "abandonButton", abandon);
            Set(pause, "menuButton", menu);
            Set(pause, "quitButton", quit);
            r.SetActive(false);
            return go;
        }

        // ---------------------------------------------------------- Tutorial
        public static TutorialView BuildTutorial(Transform root)
        {
            var go = Node("Tutorial", root);
            Stretch(RT(go));
            var view = go.AddComponent<TutorialView>();
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1320, 800));

            var title = Txt("Titulo", panel.transform, "", 46, TextAlignmentOptions.Center, TextDark, 28);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1080, 70));
            var body = Txt("Texto", panel.transform, "", 32, TextAlignmentOptions.TopLeft, TextDark, 22);
            Stretch(body.rectTransform, 70, 140, 70, 140);
            var page = Txt("Pagina", panel.transform, "1 / 1", 28, TextAlignmentOptions.Center, TextBrown, 18);
            Place(page.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(200, 50));

            var prev = Btn("Anterior", panel.transform, "Anterior", 28, out _);
            Place(RT(prev), new Vector2(0, 0), new Vector2(0, 0), new Vector2(50, 36), new Vector2(280, 68));
            var next = Btn("Siguiente", panel.transform, "Siguiente", 28, out var nextLabel);
            Place(RT(next), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-50, 36), new Vector2(280, 68));
            var close = Btn("Cerrar", panel.transform, "X", 34, out _, SquareSprite);
            Place(RT(close), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(68, 68));

            Set(view, "titleText", title);
            Set(view, "bodyText", body);
            Set(view, "pageText", page);
            Set(view, "prevButton", prev);
            Set(view, "nextButton", next);
            Set(view, "nextLabel", nextLabel);
            Set(view, "closeButton", close);
            return view;
        }

        // ------------------------------------------------------ Configuración
        public static SettingsView BuildSettings(Transform root)
        {
            var go = Node("Configuracion", root);
            Stretch(RT(go));
            var view = go.AddComponent<SettingsView>();
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(920, 540));

            var title = Txt("Titulo", panel.transform, "Configuración", 46, TextAlignmentOptions.Center, TextDark, 28);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(800, 70));

            Slider Row(string label, float y)
            {
                var t = Txt(label, panel.transform, label, 32, TextAlignmentOptions.MidlineLeft, TextDark, 20);
                Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-250, y), new Vector2(280, 60));
                var s = MakeSlider("Deslizador" + label, panel.transform);
                Place(RT(s), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(120, y), new Vector2(480, 64));
                return s;
            }

            var music = Row("Música", -150);
            var sfx = Row("Efectos", -250);
            var close = Btn("Cerrar", panel.transform, "Cerrar", 30, out _);
            Place(RT(close), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 72));

            Set(view, "musicSlider", music);
            Set(view, "sfxSlider", sfx);
            Set(view, "closeButton", close);
            return view;
        }

        // ------------------------------------------------------ Confirmación
        public static ConfirmView BuildConfirm(Transform root)
        {
            var go = Node("Confirmacion", root);
            Stretch(RT(go));
            var view = go.AddComponent<ConfirmView>();
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1060, 460));
            var msg = Txt("Mensaje", panel.transform, "", 32, TextAlignmentOptions.Center, TextDark, 20);
            Stretch(msg.rectTransform, 50, 130, 50, 40);
            var cancel = Btn("Cancelar", panel.transform, "Cancelar", 30, out _);
            Place(RT(cancel), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 40), new Vector2(330, 72));
            var ok = Btn("Confirmar", panel.transform, "Confirmar", 30, out var okLabel);
            Place(RT(ok), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 40), new Vector2(330, 72));
            Set(view, "messageText", msg);
            Set(view, "confirmButton", ok);
            Set(view, "confirmLabel", okLabel);
            Set(view, "cancelButton", cancel);
            return view;
        }

        // -------------------------------------------------------- Dinámicas
        private static DynamicHUDView BuildDynamicHud(Transform root)
        {
            var panel = Panel("DinamicaHUD", root, new Vector2(0.5f, 1), Vector2.zero, new Vector2(960, 160));
            panel.rectTransform.pivot = new Vector2(0.5f, 1);
            panel.rectTransform.anchoredPosition = new Vector2(0, -110);
            panel.raycastTarget = false;
            var view = panel.gameObject.AddComponent<DynamicHUDView>();
            var q = Txt("Pregunta", panel.transform, "", 28, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(q.rectTransform, 24, 52, 170, 14);
            q.fontStyle = FontStyles.Bold;
            var hint = Txt("Indicacion", panel.transform, "", 24, TextAlignmentOptions.Center, TextBrown, 16);
            Stretch(hint.rectTransform, 24, 10, 170, 112);
            var timer = Img("Temporizador", panel.transform, ButtonSprite);
            Place(timer.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(140, 70));
            var timerText = Txt("Texto", timer.transform, "00:00", 32, TextAlignmentOptions.Center, TextDark, 20);
            Stretch(timerText.rectTransform, 8, 4, 8, 4);
            Set(view, "questionText", q);
            Set(view, "hintText", hint);
            Set(view, "timerRoot", timer.gameObject);
            Set(view, "timerText", timerText);
            return view;
        }

        private static DynamicPromptView BuildDynamicPrompt(Transform root)
        {
            var panel = Panel("DinamicaAviso", root, new Vector2(0.5f, 0), Vector2.zero, new Vector2(1000, 380));
            panel.rectTransform.pivot = new Vector2(0.5f, 0);
            panel.rectTransform.anchoredPosition = new Vector2(0, 40);
            var view = panel.gameObject.AddComponent<DynamicPromptView>();
            var title = Txt("Titulo", panel.transform, "", 38, TextAlignmentOptions.Center, TextDark, 24);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(920, 56));
            var body = Txt("Texto", panel.transform, "", 30, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(body.rectTransform, 40, 120, 40, 86);
            var accept = Btn("Aceptar", panel.transform, "Aceptar", 30, out var acceptLabel);
            Place(RT(accept), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(190, 30), new Vector2(340, 76));
            var reject = Btn("Rechazar", panel.transform, "Rechazar", 30, out var rejectLabel);
            Place(RT(reject), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 30), new Vector2(340, 76));
            Set(view, "titleText", title);
            Set(view, "bodyText", body);
            Set(view, "acceptButton", accept);
            Set(view, "acceptLabel", acceptLabel);
            Set(view, "rejectButton", reject);
            Set(view, "rejectLabel", rejectLabel);
            return view;
        }

        /// <summary>Encabezado común de los minijuegos en pantalla: pregunta y temporizador.</summary>
        internal static Image MinigameFrame(string name, Transform root, string title, out GameObject go, out TextMeshProUGUI situation,
            out TextMeshProUGUI question, out GameObject timerRoot, out TextMeshProUGUI timerText)
        {
            go = Node(name, root);
            Stretch(RT(go));
            Overlay(go.transform);
            var panel = Panel("Panel", go.transform, Center, Vector2.zero, new Vector2(1560, 1000));
            var t = Txt("Titulo", panel.transform, title, 40, TextAlignmentOptions.MidlineLeft, TextDark, 24);
            Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -22), new Vector2(900, 60));
            // La situación del caso se mantiene visible mientras se juega (también al reintentar).
            var sitBox = Img("Situacion", panel.transform, PanelSprite, new Color(1f, 0.96f, 0.88f));
            Place(sitBox.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1480, 150));
            situation = Txt("Texto", sitBox.transform, "", 24, TextAlignmentOptions.MidlineLeft, TextDark, 14);
            Stretch(situation.rectTransform, 22, 10, 22, 10);
            question = Txt("Pregunta", panel.transform, "", 28, TextAlignmentOptions.MidlineLeft, new Color(0.36f, 0.2f, 0.15f), 18);
            Place(question.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -246), new Vector2(1480, 76));
            question.fontStyle = FontStyles.Bold;
            var timer = Img("Temporizador", panel.transform, ButtonSprite);
            Place(timer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -18), new Vector2(330, 68));
            timerText = Txt("Texto", timer.transform, "", 32, TextAlignmentOptions.Center, TextDark, 20);
            Stretch(timerText.rectTransform, 10, 4, 10, 4);
            timerRoot = timer.gameObject;
            return panel;
        }

        private static System.Collections.Generic.Dictionary<string, Object> BuildRain(Transform root)
        {
            var panel = MinigameFrame("LluviaRespuestas", root, "Lluvia de respuestas", out var go, out var situation, out var question, out var timerRoot, out var timerText);

            var area = Img("Cielo", panel.transform, null, new Color(0.62f, 0.83f, 0.8f));
            Place(area.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1480, 630));
            area.gameObject.AddComponent<RectMask2D>();

            var token = Img("Respuesta", area.transform, PanelSprite);
            Place(token.rectTransform, Center, Center, Vector2.zero, new Vector2(440, 104));
            var tokenText = Txt("Texto", token.transform, "", 26, TextAlignmentOptions.Center, TextDark, 15);
            Stretch(tokenText.rectTransform, 16, 8, 16, 8);
            var tokenView = token.gameObject.AddComponent<RainToken>();
            Set(tokenView, "label", tokenText);

            var basketSprite = LoadSprite("Assets/Sprout Lands - Sprites - premium pack/Objects/Piknik basket.png", "Piknik basket_0");
            var basket = Img("Canasta", area.transform, basketSprite, Color.white, false);
            Place(basket.rectTransform, Center, Center, new Vector2(0, -245), new Vector2(170, 130));

            var hint = Txt("Ayuda", area.transform, "A / D  o  flechas  o  ratón", 22, TextAlignmentOptions.Center, new Color(0.25f, 0.4f, 0.38f), 14);
            Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(600, 32));

            go.SetActive(false);
            return new System.Collections.Generic.Dictionary<string, Object>
            {
                { "root", go }, { "situationText", situation }, { "questionText", question }, { "timerRoot", timerRoot }, { "timerText", timerText },
                { "playArea", area.rectTransform }, { "basket", basket.rectTransform }, { "tokenTemplate", tokenView }
            };
        }

        private static System.Collections.Generic.Dictionary<string, object> BuildSort(Transform root)
        {
            var panel = MinigameFrame("Clasificacion", root, "Clasifica el caso", out var go, out var situation, out var question, out var timerRoot, out var timerText);

            var card = Img("Ficha", panel.transform, ButtonSprite);
            card.raycastTarget = true;
            Place(card.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -336), new Vector2(420, 140));
            card.gameObject.AddComponent<CanvasGroup>();
            var cardView = card.gameObject.AddComponent<SortCard>();
            var cardText = Txt("Texto", card.transform, "", 30, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(cardText.rectTransform, 18, 12, 18, 12);
            var drag = Txt("Indicacion", panel.transform, "Arrastra la ficha hasta un casillero", 24, TextAlignmentOptions.Center, TextBrown, 16);
            Place(drag.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -482), new Vector2(800, 34));

            var row = Node("Casilleros", panel.transform);
            Place(RT(row), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(1480, 400));
            var layout = Layout<HorizontalLayoutGroup>(row, 20, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter);
            layout.childForceExpandHeight = true;
            layout.childControlHeight = true;

            var bins = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var bin = Img($"Casillero{(char)('A' + i)}", row.transform, PanelSprite, Color.white);
                bin.raycastTarget = true;
                var inner = Img("Fondo", bin.transform, null, new Color(0.55f, 0.36f, 0.27f, 0.12f));
                Stretch(inner.rectTransform, 14, 14, 14, 14);
                var label = Txt("Texto", bin.transform, "", 26, TextAlignmentOptions.Center, TextDark, 15);
                Stretch(label.rectTransform, 22, 20, 22, 20);
                var binView = bin.gameObject.AddComponent<SortBin>();
                Set(binView, "label", label);
                Set(binView, "background", bin);
                bins[i] = binView;
            }

            go.SetActive(false);
            return new System.Collections.Generic.Dictionary<string, object>
            {
                { "root", go }, { "situationText", situation }, { "questionText", question }, { "timerRoot", timerRoot }, { "timerText", timerText },
                { "card", cardView }, { "cardText", cardText }, { "bins", bins }
            };
        }

        // ----------------------------------------------------- Notificaciones
        private static void BuildToasts(Transform root)
        {
            var go = Node("Notificaciones", root);
            Place(RT(go), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(980, 400));
            var toast = go.AddComponent<ToastView>();
            var layout = Layout<VerticalLayoutGroup>(go, 12, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter);
            layout.childForceExpandWidth = true;

            var item = Img("Aviso", go.transform, PanelSprite);
            Pref(item, -1, 84);
            item.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var itemView = item.gameObject.AddComponent<ToastItem>();
            var icon = Img("Icono", item.transform, null, Color.white, false);
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(56, 56));
            var text = Txt("Texto", item.transform, "", 30, TextAlignmentOptions.Center, TextDark, 18);
            Stretch(text.rectTransform, 86, 6, 30, 6);
            Set(itemView, "text", text);
            Set(itemView, "icon", icon);

            Set(toast, "template", itemView);
            Set(toast, "container", go.transform);
        }

        // =====================================================================
        //  MENÚ PRINCIPAL
        // =====================================================================

        [MenuItem("Partida Doble/3. Construir menú principal (escena abierta)", priority = 3)]
        public static void BuildMainMenu()
        {
            LoadTheme();
            DestroyIfExists("PD_Menu");
            EnsureEventSystem();

            var canvas = MakeCanvas("PD_Menu", null, 10);
            var root = canvas.transform;
            var menu = canvas.gameObject.AddComponent<MainMenuController>();

            var bg = Img("Fondo", root, null, new Color(0.6f, 0.82f, 0.78f));
            Stretch(bg.rectTransform);
            PartidaDobleMenuBackground.Apply(root); // paisaje del archipiélago con movimiento lento

            var titlePanel = Panel("Titulo", root, new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(1100, 240));
            var title = Txt("Texto", titlePanel.transform, "PARTIDA DOBLE", 96, TextAlignmentOptions.Center, TextDark, 50);
            Stretch(title.rectTransform, 20, 80, 20, 20);
            var subtitle = Txt("Subtitulo", titlePanel.transform, "Videojuego académico de Contaduría Pública", 32, TextAlignmentOptions.Center, TextBrown, 18);
            Stretch(subtitle.rectTransform, 20, 24, 20, 150);

            var bunny = Img("ContaBunny", root, LoadSprite(UIPack + "UI Sprites/Dialouge UI/Emotes/Teemo premium emote animations sprite sheet-export.png",
                "Teemo premium emote animations sprite sheet-export_21"), Color.white, false);
            Place(bunny.rectTransform, Center, Center, new Vector2(-560, -140), new Vector2(320, 320));

            var list = Node("Botones", root);
            Place(RT(list), Center, new Vector2(0.5f, 1), new Vector2(0, 120), new Vector2(520, 560));
            Layout<VerticalLayoutGroup>(list, 18, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter);

            Button Item(string n, string label)
            {
                var b = Btn(n, list.transform, label, 34, out _);
                Pref(b, -1, 88);
                return b;
            }

            var newGame = Item("NuevaPartida", "Nueva partida");
            var cont = Item("Continuar", "Continuar");
            var tutorialBtn = Item("Tutorial", "Tutorial");
            var settingsBtn = Item("Configuracion", "Configuración");
            var quit = Item("Salir", "Salir");

            var credit = Txt("Creditos", root, "Universidad de Cundinamarca · Programa de Contaduría Pública", 24, TextAlignmentOptions.Center, new Color(0.3f, 0.42f, 0.4f), 16);
            Place(credit.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1400, 40));
            credit.text = "Universidad de Cundinamarca - Programa de Contaduría Pública";

            var tutorial = BuildTutorial(root);
            var settings = BuildSettings(root);
            var confirm = BuildConfirm(root);
            tutorial.gameObject.SetActive(false);
            settings.gameObject.SetActive(false);
            confirm.gameObject.SetActive(false);

            Set(menu, "newGameButton", newGame);
            Set(menu, "continueButton", cont);
            Set(menu, "tutorialButton", tutorialBtn);
            Set(menu, "settingsButton", settingsBtn);
            Set(menu, "quitButton", quit);
            Set(menu, "confirm", confirm);
            Set(menu, "settings", settings);
            Set(menu, "tutorial", tutorial);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Partida Doble] Menú principal construido.");
        }
    }
}

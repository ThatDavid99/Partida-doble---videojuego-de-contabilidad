using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PartidaDoble.EditorTools
{
    /// <summary>
    /// Configura el mundo de la escena Main: zonas de las cinco islas, bloqueos de acceso,
    /// muelles de las islas de tributaria e integración y habitantes con sus retos.
    /// Las posiciones corresponden al mapa actual y pueden ajustarse moviendo los objetos de «PD_Mundo».
    /// </summary>
    public static class PartidaDobleWorldBuilder
    {
        private const string IndicatorPrefab = "Assets/Prefab/EntryBoatBox.prefab";
        private const string NpcPrefab = "Assets/Prefab/Npc V2.prefab";

        private struct NpcSpec
        {
            public string name, personaje, sheet, intro, dialogo;
            public Vector2 pos;
            public string[] retos;
            public bool story;
        }

        [MenuItem("Partida Doble/4. Configurar islas y habitantes (escena Main)", priority = 4)]
        public static void ConfigureWorld()
        {
            // Plantilla de habitante: un habitante ya configurado o el prefab «Npc V2».
            GameObject template = null;
            if (FindRoot("PD_Mundo") != null)
                template = FindRoot("PD_Mundo").GetComponentsInChildren<Interactable>(true).Select(i => i.gameObject).FirstOrDefault();
            if (template == null) template = AssetDatabase.LoadAssetAtPath<GameObject>(NpcPrefab);
            if (template == null) { Debug.LogError("[Partida Doble] No se encontró una plantilla de habitante (" + NpcPrefab + ")."); return; }

            // La plantilla se copia antes de borrar el mundo anterior, por si proviene de él.
            var templateCopy = Object.Instantiate(template);
            templateCopy.name = "_PlantillaHabitante";
            foreach (var mb in templateCopy.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);
            for (int i = templateCopy.transform.childCount - 1; i >= 0; i--)
                if (templateCopy.transform.GetChild(i).name != "Body") Object.DestroyImmediate(templateCopy.transform.GetChild(i).gameObject);

            var old = FindRoot("PD_Mundo");
            if (old != null) Object.DestroyImmediate(old);
            var world = new GameObject("PD_Mundo").transform;

            BuildZones(new GameObject("Zonas").transform, world);
            BuildGates(world);
            BuildPiers(world);
            BuildNpcs(world, templateCopy);
            Object.DestroyImmediate(templateCopy);
            SetupPlayer();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Partida Doble] Islas y habitantes configurados.");
        }

        private static GameObject FindRoot(string name) =>
            EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

        // ------------------------------------------------------------ Zonas
        private static void BuildZones(Transform zones, Transform world)
        {
            zones.SetParent(world, false);
            Box(zones, "Zona Isla Base", "base", new Rect(-14, -20, 49, 31));
            Box(zones, "Zona Costos", "costos", new Rect(80, 0, 17, 14.5f));
            // Las zonas no deben solaparse entre islas distintas.
            Box(zones, "Zona Tributaria", "tributaria", new Rect(-42, -57, 59, 36));
            Box(zones, "Zona Tributaria (brazo norte)", "tributaria", new Rect(-42, -21, 15, 5));
            Box(zones, "Zona Integracion", "integracion", new Rect(44, -64, 52, 47));

            // La isla de contabilidad rodea a la de costos: polígono con un hueco.
            var go = new GameObject("Zona Contabilidad");
            go.transform.SetParent(zones, false);
            var poly = go.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.pathCount = 2;
            poly.SetPath(0, RectPath(new Rect(58, -15.5f, 64, 52.5f)));
            poly.SetPath(1, RectPath(new Rect(80, 0, 17, 14.5f)));
            go.AddComponent<IslandZone>().islaId = "contabilidad";
        }

        private static Vector2[] RectPath(Rect r) => new[]
        {
            new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax)
        };

        private static void Box(Transform parent, string name, string isla, Rect r)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = r.center;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = r.size;
            go.AddComponent<IslandZone>().islaId = isla;
        }

        // ---------------------------------------------------------- Bloqueos
        private static void BuildGates(Transform world)
        {
            // Puentes que llevan de la isla de contabilidad a la de costos.
            var gateGo = new GameObject("Bloqueo Costos (puentes)");
            gateGo.transform.SetParent(world, false);
            var gate = gateGo.AddComponent<IslandGate>();
            gate.islaId = "costos";

            var b1 = Blocker(gateGo.transform, "Puente oeste", new Vector2(77.5f, 6.9f), new Vector2(1f, 2f), gate);
            var b2 = Blocker(gateGo.transform, "Puente sur", new Vector2(91.5f, -2.5f), new Vector2(2f, 1f), gate);
            UIKit.SetArray(gate, "bloqueos", new Object[] { b1.GetComponent<Collider2D>(), b2.GetComponent<Collider2D>() });
            UIKit.SetArray(gate, "visualesBloqueo", new Object[] { b1.transform.GetChild(0).gameObject, b2.transform.GetChild(0).gameObject });
        }

        private static GameObject Blocker(Transform parent, string name, Vector2 pos, Vector2 size, IslandGate gate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = LayerMask.NameToLayer("Obstacle") >= 0 ? LayerMask.NameToLayer("Obstacle") : 0;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            var blocker = go.AddComponent<GateBlocker>();
            UIKit.Set(blocker, "gate", gate);

            var visual = new GameObject("Candado");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = UIKit.SpriteAtCell(UIKit.EmojiSheet, 3, 8);
            sr.sortingLayerName = "UI";
            sr.sortingOrder = 50;
            return go;
        }

        // ------------------------------------------------------------ Muelles
        private static void BuildPiers(Transform world)
        {
            var piers = FindRoot("Pier Parent");
            var source = piers != null ? piers.transform.Cast<Transform>().FirstOrDefault(t => t.GetComponent<PolygonCollider2D>() != null) : null;
            if (source == null) { Debug.LogWarning("[Partida Doble] No se encontró un muelle de referencia."); return; }

            var parent = new GameObject("Muelles").transform;
            parent.SetParent(world, false);
            Pier(source, parent, "Muelle Tributaria", new Vector2(9f, -36.45f), "tributaria");
            Pier(source, parent, "Muelle Integracion", new Vector2(57f, -18.45f), "integracion");

            // Destinos de la guía de navegación en los muelles que ya existían.
            foreach (Transform t in piers.transform)
            {
                if (t.GetComponent<PolygonCollider2D>() == null) continue;
                bool isBase = Vector2.Distance(t.position, new Vector2(-6f, -18.5f)) < 3f;
                bool isMarket = Vector2.Distance(t.position, new Vector2(63.3f, 9.7f)) < 3f;
                if (!isBase && !isMarket) continue;
                if (!t.TryGetComponent(out IslandDock dock)) dock = t.gameObject.AddComponent<IslandDock>();
                dock.islas = isBase ? new[] { "base" } : new[] { "contabilidad", "costos" };
                EditorUtility.SetDirty(dock);
            }

            // El muelle de la isla de contabilidad no necesita bloqueo: es la primera isla temática.
        }

        private static void Pier(Transform source, Transform parent, string name, Vector2 pos, string isla)
        {
            var p = Object.Instantiate(source.gameObject, parent);
            p.name = name;
            p.transform.position = pos;
            p.transform.rotation = Quaternion.Euler(0, 0, 180f);
            p.tag = "Pier";
            p.AddComponent<IslandGate>().islaId = isla;
            if (!p.TryGetComponent(out IslandDock dock)) dock = p.AddComponent<IslandDock>();
            dock.islas = new[] { isla };
        }

        // ---------------------------------------------------------- Habitantes
        private static void BuildNpcs(Transform world, GameObject template)
        {
            var parent = new GameObject("Habitantes").transform;
            parent.SetParent(world, false);
            var indicator = AssetDatabase.LoadAssetAtPath<GameObject>(IndicatorPrefab);
            var marker = UIKit.SpriteAtCell(UIKit.EmojiSheet, 5, 8);

            var specs = new[]
            {
                // Isla base
                Story("Guía del Puerto", "Guía del Puerto", "Niña", new Vector2(-3f, -15.6f), "base_guia"),
                // Contabilidad (posiciones de los habitantes que ya existían en el mercado)
                Giver("Gerente de Eco Andes", "free_character_spritesheet_by-cupnooble", new Vector2(65.68f, 17.48f), "C01", "c01_intro"),
                Giver("Encargada de Bodega", "Niña", new Vector2(78.51f, 33.18f), "C02", "c02_intro"),
                Giver("Cajero del Mercado", "Azul", new Vector2(101f, 30.41f), "C08", "c08_intro"),
                // Costos
                Story("CostBot 3000", "CostBot 3000", "Morado", new Vector2(88.5f, 11.5f), "costos_bienvenida"),
                Giver("Jefe de Bodega", "Azul", new Vector2(84f, 8.5f), "K05", "k05_intro"),
                Giver("Jefa de Planta", "Niña", new Vector2(93.5f, 8.5f), "K02", "k02_intro"),
                Giver("Analista de Costos", "Amarillo", new Vector2(89f, 4.5f), "K10", "k10_intro"),
                // Tributaria
                Story("TributaMentor", "TributaMentor", "Niña", new Vector2(10f, -41f), "tributaria_bienvenida"),
                Giver("Laura", "Niña", new Vector2(-3f, -44f), "T02", "t02_intro"),
                Giver("Comerciante de Fusagasugá", "Azul", new Vector2(-17f, -45f), "T03", "t03_intro"),
                Giver("Funcionario de la DIAN", "Morado", new Vector2(-33f, -31f), "T08", "t08_intro"),
                // Integración
                Story("Master Contable Supremo", "Master Contable Supremo", "Amarillo", new Vector2(58f, -23.5f), "integracion_bienvenida"),
                Giver("Analista Financiera", "Niña", new Vector2(68f, -31f), "I01", "i01_intro"),
                Giver("Gerente General", "free_character_spritesheet_by-cupnooble", new Vector2(82f, -34f), "I09", "i09_intro"),
                Giver("Asesor Tributario", "Amarillo", new Vector2(76f, -48f), "I05", "i05_intro"),
            };

            foreach (var s in specs)
            {
                var npc = Object.Instantiate(template, parent);
                npc.name = s.name;
                npc.transform.position = s.pos;
                var body = npc.transform.Find("Body");
                var sprite = PartidaDobleSetup.NpcSprite(s.sheet);
                if (body != null)
                {
                    var bodySr = body.GetComponent<SpriteRenderer>();
                    if (sprite != null) bodySr.sprite = sprite;
                    // Misma capa y orden por profundidad que el jugador.
                    bodySr.sortingLayerName = "Player";
                    if (!body.TryGetComponent(out YSorting _)) body.gameObject.AddComponent<YSorting>();
                }

                if (!npc.TryGetComponent(out CircleCollider2D circle)) circle = npc.AddComponent<CircleCollider2D>();
                circle.isTrigger = true;
                circle.radius = 1.6f;

                Interactable it;
                if (s.story)
                {
                    var story = npc.AddComponent<StoryNPC>();
                    story.personaje = s.personaje;
                    story.dialogo = s.dialogo;
                    it = story;
                }
                else
                {
                    var giver = npc.AddComponent<ChallengeGiver>();
                    giver.personaje = s.personaje;
                    giver.retos = s.retos;
                    giver.dialogoIntro = s.intro;
                    giver.dialogoCompletado = "gracias_generico";

                    var m = new GameObject("RetoPendiente");
                    m.transform.SetParent(npc.transform, false);
                    m.transform.localPosition = new Vector3(0, 1.9f, 0);
                    m.transform.localScale = Vector3.one * 0.6f;
                    var sr = m.AddComponent<SpriteRenderer>();
                    sr.sprite = marker;
                    sr.sortingLayerName = "UI";
                    sr.sortingOrder = 90;
                    m.AddComponent<LevitatingObject>();
                    UIKit.Set(giver, "pendingMarker", m);
                    it = giver;
                }

                UIKit.Set(it, "indicatorPrefab", indicator);
            }
        }

        private static NpcSpec Giver(string personaje, string sheet, Vector2 pos, string reto, string intro) =>
            new NpcSpec { name = personaje, personaje = personaje, sheet = sheet, pos = pos, retos = new[] { reto }, intro = intro };

        private static NpcSpec Story(string name, string personaje, string sheet, Vector2 pos, string dialogo) =>
            new NpcSpec { name = name, personaje = personaje, sheet = sheet, pos = pos, dialogo = dialogo, story = true };

        // ------------------------------------------------------------ Jugador
        private static void SetupPlayer()
        {
            var player = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            if (player == null) return;

            // Punto de partida de una nueva partida: la isla base, junto al muelle.
            player.transform.position = new Vector3(0f, -15.6f, player.transform.position.z);

            if (!player.TryGetComponent(out YSorting _)) player.gameObject.AddComponent<YSorting>();
            if (!player.TryGetComponent(out PlayerEmote emote)) emote = player.gameObject.AddComponent<PlayerEmote>();
            var bubbleT = player.transform.Find("Emoticono");
            if (bubbleT == null)
            {
                var b = new GameObject("Emoticono");
                b.transform.SetParent(player.transform, false);
                b.transform.localPosition = new Vector3(0, 1.4f, 0);
                b.transform.localScale = Vector3.one * 0.7f;
                var sr = b.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "UI";
                sr.sortingOrder = 100;
                bubbleT = b.transform;
            }
            UIKit.Set(emote, "bubble", bubbleT.GetComponent<SpriteRenderer>());
        }
    }
}

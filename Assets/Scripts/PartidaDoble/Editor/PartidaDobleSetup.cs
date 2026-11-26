using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace PartidaDoble.EditorTools
{
    /// <summary>Crea y actualiza los assets de configuración del juego (islas, tienda, insignias, personajes, audio).</summary>
    public static class PartidaDobleSetup
    {
        public const string Root = "Assets/PartidaDoble";
        public const string IslandsFolder = Root + "/Islas";
        public const string ConfigPath = "Assets/Resources/PartidaDobleConfig.asset";
        public const string AudioPath = "Assets/Resources/PartidaDobleAudio.asset";
        public const string Characters = "Assets/Sprout Sorry pack/Tests/";

        [MenuItem("Partida Doble/1. Configurar assets", priority = 1)]
        public static void SetupAssets()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder(Root);
            EnsureFolder(IslandsFolder);

            SetBorder(UIKit.Sheet, "ALL UI ASSETS on one sheet_477", new Vector4(5, 5, 5, 5));
            SetBorder(UIKit.Sheet, "ALL UI ASSETS on one sheet_37", new Vector4(5, 5, 5, 5));
            SetBorder(UIKit.BigButton, "UI Big Play Button_1", new Vector4(5, 5, 5, 5));
            UIKit.LoadTheme();

            var islands = CreateIslands();
            CreateConfig(islands);
            CreateAudioLibrary();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Partida Doble] Assets configurados.");
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static void SetBorder(string path, string spriteName, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning($"No se encontró {path}"); return; }
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            bool changed = false;
            foreach (var r in rects)
            {
                if (r.name != spriteName || r.border == border) continue;
                r.border = border;
                changed = true;
            }
            if (!changed) return;
            dp.SetSpriteRects(rects);
            dp.Apply();
            importer.SaveAndReimport();
        }

        private static List<IslandConfig> CreateIslands()
        {
            var list = new List<IslandConfig>
            {
                Island("1_IslaBase", "base", "Isla Base", "Punto de partida", 1,
                    "Punto de partida del recorrido.", new string[0], "base_bienvenida", "", ""),
                Island("2_Contabilidad", "contabilidad", "Isla del Mercado Contable", "Contabilidad", 2,
                    "Identificar los elementos fundamentales de los estados financieros conforme a los marcos contables vigentes.",
                    new[] { "C01", "C02", "C08" }, "contabilidad_bienvenida", "contabilidad_cierre", "contabilidad"),
                Island("3_Costos", "costos", "Isla de la Fábrica de los Costos", "Costos", 3,
                    "Aplicar los conceptos fundamentales de los sistemas de costos de producción.",
                    new[] { "K05", "K02", "K10" }, "costos_bienvenida", "costos_cierre", "costos"),
                Island("4_Tributaria", "tributaria", "Isla del Reino Tributario", "Tributaria", 4,
                    "Reconocer los principios y normas que rigen los tributos en Colombia en los ámbitos nacional, departamental y municipal.",
                    new[] { "T02", "T03", "T08" }, "tributaria_bienvenida", "tributaria_cierre", "tributaria"),
                Island("5_Integracion", "integracion", "Isla del Gran Desafío Empresarial", "Integración", 5,
                    "Integrar los contenidos de las tres áreas en situaciones que exigen cálculo e interpretación.",
                    new[] { "I01", "I09", "I05" }, "integracion_bienvenida", "integracion_cierre", "integracion"),
            };
            return list;
        }

        private static IslandConfig Island(string file, string id, string nombre, string area, int orden, string proposito,
            string[] retos, string bienvenida, string cierre, string insignia)
        {
            string path = $"{IslandsFolder}/{file}.asset";
            var isla = AssetDatabase.LoadAssetAtPath<IslandConfig>(path);
            bool isNew = isla == null;
            if (isNew) isla = ScriptableObject.CreateInstance<IslandConfig>();
            // Solo se rellenan los valores al crear el asset, para no sobrescribir cambios hechos a mano.
            if (isNew)
            {
                isla.id = id;
                isla.nombre = nombre;
                isla.area = area;
                isla.orden = orden;
                isla.proposito = proposito;
                isla.retos = retos;
                isla.dialogoBienvenida = bienvenida;
                isla.dialogoCierre = cierre;
                isla.insigniaId = insignia;
                AssetDatabase.CreateAsset(isla, path);
            }
            return isla;
        }

        private static void CreateConfig(List<IslandConfig> islands)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<PartidaDobleConfig>(ConfigPath);
            bool isNew = cfg == null;
            if (isNew)
            {
                cfg = ScriptableObject.CreateInstance<PartidaDobleConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }

            cfg.islas = islands;

            if (isNew || cfg.emoticonos.Count == 0)
            {
                cfg.emoticonos = new List<EmoteItem>
                {
                    Emote("aprobado", "Aprobado", 100, 6, 2),
                    Emote("genial", "Genial", 150, 3, 3),
                    Emote("sorpresa", "¡Sorpresa!", 150, 5, 3),
                    Emote("pensativo", "Pensativo", 200, 9, 2),
                    Emote("enamorado", "Encantado", 250, 3, 5),
                    Emote("estudioso", "Estudioso", 300, 7, 5),
                };
            }

            if (isNew || cfg.insignias.Count == 0)
            {
                cfg.insignias = new List<BadgeDefinition>
                {
                    Badge(BadgeManager.PrimerPaso, "Primer paso", "Resolver correctamente el primer reto.", 0, 8),
                    Badge("contabilidad", "Aprendiz NIIF", "Completar todos los retos de la isla de contabilidad.", 9, 9),
                    Badge("costos", "Maestro de Costos", "Completar todos los retos de la isla de costos.", 5, 9),
                    Badge("tributaria", "Guardián Tributario", "Completar todos los retos de la isla de tributaria.", 2, 9),
                    Badge("integracion", "Maestro Contable del Archipiélago", "Completar todos los retos de la isla de integración.", 7, 9),
                    Badge(BadgeManager.SinErrores, "Sin errores", "Completar una isla sin respuestas incorrectas.", 1, 8),
                    Badge(BadgeManager.Coleccionista, "Coleccionista", "Adquirir todos los emoticonos de la tienda.", 0, 7),
                    Badge(BadgeManager.RecorridoCompleto, "Recorrido completo", "Alcanzar el 100 % de avance global.", 6, 5),
                };
            }

            var bunny = UIKit.LoadSprite(UIKit.UIPack + "UI Sprites/Dialouge UI/Emotes/Teemo premium emote animations sprite sheet-export.png",
                "Teemo premium emote animations sprite sheet-export_21");
            cfg.retratoPorDefecto = NpcSprite("free_character_spritesheet_by-cupnooble");
            if (isNew || cfg.personajes.Count == 0)
            {
                cfg.personajes = new List<CharacterProfile>
                {
                    Character("ContaBunny", bunny),
                    Character("Guía del Puerto", NpcSprite("Niña")),
                    Character("Aviso del Mercado", UIKit.SpriteAtCell(UIKit.EmojiSheet, 5, 8)),
                    Character("CostBot 3000", NpcSprite("Morado")),
                    Character("TributaMentor", NpcSprite("Niña")),
                    Character("Master Contable Supremo", NpcSprite("Amarillo")),
                    Character("Gerente de Eco Andes", NpcSprite("free_character_spritesheet_by-cupnooble")),
                    Character("Encargada de Bodega", NpcSprite("Niña")),
                    Character("Cajero del Mercado", NpcSprite("Azul")),
                    Character("Jefe de Bodega", NpcSprite("Azul")),
                    Character("Jefa de Planta", NpcSprite("Niña")),
                    Character("Analista de Costos", NpcSprite("Amarillo")),
                    Character("Laura", NpcSprite("Niña")),
                    Character("Comerciante de Fusagasugá", NpcSprite("Azul")),
                    Character("Funcionario de la DIAN", NpcSprite("Morado")),
                    Character("Analista Financiera", NpcSprite("Niña")),
                    Character("Gerente General", NpcSprite("free_character_spritesheet_by-cupnooble")),
                    Character("Asesor Tributario", NpcSprite("Amarillo")),
                };
            }

            EditorUtility.SetDirty(cfg);
        }

        private static EmoteItem Emote(string id, string nombre, int costo, int col, int row) =>
            new EmoteItem { id = id, nombre = nombre, costo = costo, icono = UIKit.SpriteAtCell(UIKit.EmojiSheet, col, row) };

        private static BadgeDefinition Badge(string id, string nombre, string desc, int col, int row) =>
            new BadgeDefinition { id = id, nombre = nombre, descripcion = desc, icono = UIKit.SpriteAtCell(UIKit.EmojiSheet, col, row) };

        private static CharacterProfile Character(string nombre, Sprite s) => new CharacterProfile { nombre = nombre, retrato = s };

        /// <summary>Primer cuadro (de frente) de una hoja de personaje.</summary>
        public static Sprite NpcSprite(string sheet)
        {
            string path = Characters + sheet + ".png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
            if (sprites.Count == 0) return null;
            // Cuadro quieto de frente: fila central, quinta columna (en todas las hojas de 128x96).
            // Se busca por posición porque algunas hojas numeran sus cuadros de otra forma.
            var front = sprites.FirstOrDefault(s => s.rect.Contains(new Vector2(72f, 43f)));
            return front ?? sprites.FirstOrDefault(s => s.name.EndsWith("_12")) ?? sprites.FirstOrDefault(s => s.name.EndsWith("_0")) ?? sprites[0];
        }

        private static void CreateAudioLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AudioPath);
            if (lib != null) return;
            lib = ScriptableObject.CreateInstance<AudioLibrary>();
            const string a = "Assets/Sprout Sorry pack/Audio/";
            lib.clic = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "bip_1.wav");
            lib.correcto = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "bing_1.wav");
            lib.incorrecto = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "boo_1.wav");
            lib.islaHabilitada = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "flute_1.wav");
            lib.insignia = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "flute_2.wav");
            lib.compra = AssetDatabase.LoadAssetAtPath<AudioClip>(a + "blup_1.wav");
            AssetDatabase.CreateAsset(lib, AudioPath);
        }
    }
}

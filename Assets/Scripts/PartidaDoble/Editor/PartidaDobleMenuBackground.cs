using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static PartidaDoble.EditorTools.UIKit;

namespace PartidaDoble.EditorTools
{
    /// <summary>
    /// Fondo ilustrado del menú principal: una vista del archipiélago (generada a partir del
    /// propio mapa del juego) con un movimiento lento y una viñeta suave para que la interfaz se lea bien.
    /// </summary>
    public static class PartidaDobleMenuBackground
    {
        public const string BackgroundPath = "Assets/PartidaDoble/Sprites/FondoMenu.png";
        private const string VignettePath = "Assets/PartidaDoble/Sprites/VinetaClara.png";
        private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

        /// <summary>
        /// Aplica el fondo a la escena del menú sin cerrar la escena abierta: la abre de forma
        /// aditiva, la modifica, la guarda y la vuelve a cerrar.
        /// </summary>
        [MenuItem("Partida Doble/7. Aplicar fondo ilustrado al menú principal", priority = 7)]
        public static void ApplyToMenuScene()
        {
            var menu = SceneManager.GetSceneByPath(MenuScenePath);
            bool wasOpen = menu.IsValid() && menu.isLoaded;
            if (!wasOpen) menu = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Additive);

            var canvas = menu.GetRootGameObjects().FirstOrDefault(g => g.name == "PD_Menu");
            if (canvas == null)
            {
                Debug.LogError("[Partida Doble] No se encontró PD_Menu en la escena del menú.");
            }
            else
            {
                Apply(canvas.transform);
                EditorSceneManager.MarkSceneDirty(menu);
                EditorSceneManager.SaveScene(menu);
                Debug.Log("[Partida Doble] Fondo del menú principal actualizado.");
            }

            if (!wasOpen) EditorSceneManager.CloseScene(menu, true);
        }

        /// <summary>Coloca el paisaje animado y la viñeta dentro del nodo «Fondo» del menú.</summary>
        public static void Apply(Transform menuRoot)
        {
            LoadTheme();
            var bgTf = menuRoot.Find("Fondo");
            if (bgTf == null) return;
            var bg = bgTf.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.6f, 0.82f, 0.78f); // color de respaldo (agua)

            foreach (var n in new[] { "Paisaje", "Vineta" })
            {
                var old = bgTf.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (sprite != null)
            {
                var land = Img("Paisaje", bgTf, sprite, Color.white, false);
                land.preserveAspect = false;
                Place(land.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
                var fitter = land.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
                land.gameObject.AddComponent<MenuBackground>();
            }

            var vignette = Img("Vineta", bgTf, EnsureVignette(), Color.white, false);
            vignette.preserveAspect = false;
            Stretch(vignette.rectTransform);
        }

        /// <summary>Configura la importación del fondo: píxeles nítidos y sin compresión.</summary>
        public static void ConfigureBackgroundImport()
        {
            var imp = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 4096;
            imp.SaveAndReimport();
        }

        private static Sprite EnsureVignette()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(VignettePath);
            if (existing != null) return existing;
            const int w = 512, h = 288;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;           // 0 centro, 1 esquinas
                    // Viñeta clara (color crema) para suavizar el paisaje bajo los textos oscuros,
                    // más una franja inferior para que los créditos se lean bien.
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, d)) * 0.45f;
                    float v = (y + 0.5f) / h;                                    // 0 abajo, 1 arriba
                    float bottom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0f, v)) * 0.75f;
                    float a = Mathf.Clamp01(0.12f + edge + bottom);
                    px[y * w + x] = new Color32(255, 246, 228, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            System.IO.File.WriteAllBytes(VignettePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(VignettePath, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(VignettePath);
            imp.textureType = TextureImporterType.Sprite;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(VignettePath);
        }
    }
}

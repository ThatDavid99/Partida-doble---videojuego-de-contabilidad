using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PartidaDoble.EditorTools
{
    /// <summary>
    /// Agrega a las decoraciones de la escena (casas, árboles, plantas, rocas, flores, muebles,
    /// animales...) la misma configuración que ya tenían los árboles: colisionador en la base,
    /// SpriteFader + zona de oclusión para volverse semitransparentes cuando el personaje pasa
    /// por detrás, y YSorting para ordenarse por profundidad con el jugador y los NPC.
    /// Respeta lo que ya esté configurado, así que se puede ejecutar varias veces.
    /// </summary>
    public static class PartidaDobleDecorTool
    {
        // Raíces de la escena que no son decoración.
        private static readonly string[] SkipRoots =
        {
            "PD_UI", "PD_Sistemas", "PD_Mundo", "Grid", "Player", "Main Camera", "NPC", "Boats Parent",
            "Pier Parent", "CanvasSigns", "InspectUI", "EventSystem", "AstarPath", "CinemachineCamera", "Global Light 2D"
        };

        // Objetos planos sobre el suelo: no bloquean el paso ni tapan al personaje.
        private static readonly string[] FlatSprites = { "Piknik blanket" };

        // Capas de dibujo que siempre quedan por encima del personaje.
        private static readonly string[] OverPlayerLayers = { "Tres", "Buildings" };

        private const string ZoneName = "OclussionZone";

        [MenuItem("Partida Doble/5. Colisión y transparencia en decoraciones (escena abierta)", priority = 5)]
        public static void Run()
        {
            int colliders = 0, faders = 0, zones = 0, layers = 0, total = 0;
            var scene = EditorSceneManager.GetActiveScene();

            foreach (var root in scene.GetRootGameObjects())
            {
                if (SkipRoots.Contains(root.name)) continue;

                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.sprite == null || IsFlat(sr) || IsHelper(sr)) continue;
                    var go = sr.gameObject;
                    total++;
                    Undo.RegisterFullObjectHierarchyUndo(go, "Decoraciones");

                    Bounds b = sr.sprite.bounds; // espacio local, sin escala
                    float w = b.size.x, h = b.size.y;

                    // 1) Dibujo por profundidad respecto al personaje.
                    if (OverPlayerLayers.Contains(sr.sortingLayerName) || (sr.sortingLayerName == "Ground" && h > 1.2f))
                    {
                        sr.sortingLayerName = "Player";
                        layers++;
                    }
                    if (sr.sortingLayerName == "Player" && go.GetComponent<YSorting>() == null)
                        go.AddComponent<YSorting>();

                    // 2) Colisionador sólido en la base.
                    var solid = go.GetComponents<Collider2D>().FirstOrDefault(c => !c.isTrigger);
                    if (solid == null)
                    {
                        var box = go.AddComponent<BoxCollider2D>();
                        float bw = Mathf.Max(0.3f, w * 0.6f);
                        float bh = Mathf.Clamp(h * 0.3f, 0.25f, 0.9f);
                        box.size = new Vector2(bw, bh);
                        box.offset = new Vector2(b.center.x, b.min.y + bh * 0.5f);
                        colliders++;
                    }

                    // 3) Transparencia al pasar por detrás.
                    if (go.GetComponent<SpriteFader>() == null)
                    {
                        go.AddComponent<SpriteFader>();
                        faders++;
                    }

                    // La zona de oclusión cubre el sprite desde el 35 % de su altura hacia arriba: el objeto
                    // solo se vuelve transparente cuando el personaje está detrás de él.
                    var fader = go.GetComponent<SpriteFader>();
                    var existing = go.GetComponentsInChildren<OcclusionTrigger>(true)
                                     .FirstOrDefault(o => o.GetComponentInParent<SpriteFader>() == fader);
                    GameObject zone;
                    if (existing != null) zone = existing.gameObject;
                    else
                    {
                        zone = new GameObject(ZoneName);
                        zone.layer = go.layer;
                        zone.transform.SetParent(go.transform, false);
                        zone.AddComponent<OcclusionTrigger>();
                        zones++;
                    }
                    FitZone(zone, b);

                    EditorUtility.SetDirty(go);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Partida Doble] Decoraciones revisadas: {total}. Colisionadores: +{colliders}, transparencia: +{faders}, zonas de oclusión nuevas: +{zones} (todas ajustadas al umbral de altura), capas corregidas: {layers}.");
        }

        private static void FitZone(GameObject zone, Bounds b)
        {
            zone.transform.localPosition = Vector3.zero;
            zone.transform.localRotation = Quaternion.identity;
            zone.transform.localScale = Vector3.one;
            if (!zone.TryGetComponent(out BoxCollider2D trig))
            {
                foreach (var c in zone.GetComponents<Collider2D>()) Object.DestroyImmediate(c);
                trig = zone.AddComponent<BoxCollider2D>();
            }
            trig.isTrigger = true;
            // La zona va desde el umbral (35 % de la altura) hasta la parte superior del sprite.
            float umbral = zone.GetComponent<OcclusionTrigger>().umbral;
            float zoneH = b.size.y * (1f - umbral);
            trig.size = new Vector2(b.size.x * 0.9f, zoneH);
            trig.offset = new Vector2(b.center.x, b.max.y - zoneH * 0.5f);
            EditorUtility.SetDirty(trig);
        }

        private static bool IsFlat(SpriteRenderer sr) =>
            FlatSprites.Any(f => sr.sprite.name.StartsWith(f));

        // Sprites auxiliares (íconos, indicadores) que no son objetos del mundo.
        private static bool IsHelper(SpriteRenderer sr) =>
            sr.GetComponentInParent<Interactable>() != null || sr.GetComponentInParent<Boat>() != null;
    }
}

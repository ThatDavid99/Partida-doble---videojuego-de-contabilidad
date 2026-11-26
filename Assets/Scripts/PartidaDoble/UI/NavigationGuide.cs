using System.Linq;
using TMPro;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Guía de navegación: mientras el personaje va en el bote, un panel fijo en la parte
    /// superior de la pantalla muestra la isla de destino y la distancia, y una flecha que
    /// gira sobre su eje para apuntar hacia el muelle de esa isla.
    /// </summary>
    public class NavigationGuide : MonoBehaviour
    {
        [SerializeField] private Boat boat;
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject arrowFrame;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private TextMeshProUGUI label;
        [Tooltip("Velocidad con la que la flecha gira hacia la nueva dirección.")]
        [SerializeField] private float turnSpeed = 720f;
        [Tooltip("Ángulo hacia el que apunta el sprite sin rotar (180 = izquierda).")]
        [SerializeField] private float spriteAngle = 180f;

        private IslandDock[] docks;

        private void Start()
        {
            docks = FindObjectsByType<IslandDock>(FindObjectsInactive.Exclude);
            if (boat == null) boat = FindAnyObjectByType<Boat>();
            panel.SetActive(false);
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            bool sailing = boat != null && boat.IsOccupied && gm != null && gm.CanPlayerMove;
            if (panel.activeSelf != sailing) panel.SetActive(sailing);
            if (!sailing) return;

            if (boat.CanDisembark)
            {
                // Atracado en un muelle: se indica cómo bajar.
                arrowFrame.SetActive(false);
                label.text = boat.DockedIslandLocked ? "Esta isla aún está bloqueada" : "Pulsa E para desembarcar";
                return;
            }

            var goal = CurrentGoal(out var isla);
            if (goal == null)
            {
                arrowFrame.SetActive(false);
                label.text = "¡Recorriste todas las islas!\nNavega libremente";
                return;
            }

            arrowFrame.SetActive(true);
            Vector2 delta = goal.transform.position - boat.transform.position;
            label.text = $"{isla.nombre}\n{Mathf.RoundToInt(delta.magnitude)} m";

            // La cámara es ortográfica y no rota, así que la dirección en el mundo
            // coincide con la dirección en pantalla.
            float target = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - spriteAngle;
            float current = arrow.localEulerAngles.z;
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.MoveTowardsAngle(current, target, turnSpeed * Time.unscaledDeltaTime));
        }

        /// <summary>Isla objetivo: la primera habilitada que aún tiene retos pendientes.</summary>
        private IslandDock CurrentGoal(out IslandConfig isla)
        {
            isla = null;
            var pm = ProgressManager.Instance;
            if (pm == null || docks == null) return null;

            isla = PartidaDobleConfig.Instance.IslasOrdenadas
                .FirstOrDefault(i => !i.EsIslaBase && pm.IsIslandUnlocked(i.id) && !pm.IsIslandComplete(i));
            if (isla == null) return null;

            string id = isla.id;
            Vector2 from = boat.transform.position;
            return docks.Where(d => d != null && d.Serves(id))
                        .OrderBy(d => Vector2.Distance(from, d.transform.position))
                        .FirstOrDefault();
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>Base de los objetos con los que el personaje interactúa con la tecla E (RF-05).</summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] private GameObject indicatorPrefab;
        [SerializeField] private Vector3 indicatorOffset = new Vector3(0f, 1.2f, 0f);

        private static Interactable focused;
        private GameObject indicator;
        private int contacts;

        protected bool InRange => contacts > 0;

        protected virtual void Update()
        {
            if (!InRange) return;
            var gm = GameManager.Instance;
            bool can = gm != null && gm.CanInteract && focused == this;
            if (indicator != null && indicator.activeSelf != can) indicator.SetActive(can);

            var kb = Keyboard.current;
            if (can && kb != null && kb.eKey.wasPressedThisFrame)
                Interact();
        }

        protected abstract void Interact();

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            contacts++;
            focused = this;
            if (indicator == null && indicatorPrefab != null)
            {
                indicator = Instantiate(indicatorPrefab, transform.position + indicatorOffset, Quaternion.identity, transform);
                // Por encima de edificios y árboles, para que nunca quede tapado.
                foreach (var sr in indicator.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sortingLayerName = "UI";
                    sr.sortingOrder = 100;
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            contacts = Mathf.Max(0, contacts - 1);
            if (contacts > 0) return;
            if (focused == this) focused = null;
            if (indicator != null) Destroy(indicator);
            indicator = null;
        }

        protected static DialogueLine Line(string personaje, string texto) => new DialogueLine(personaje, texto);

        /// <summary>
        /// Los diálogos genéricos (p. ej. «gracias_generico») usan el hablante «Habitante» o ninguno:
        /// se reemplaza por el personaje que habla, para que aparezcan su nombre y su retrato.
        /// </summary>
        protected static System.Collections.Generic.List<DialogueLine> ForSpeaker(System.Collections.Generic.List<DialogueLine> lines, string personaje)
        {
            if (lines == null || string.IsNullOrEmpty(personaje)) return lines;
            for (int i = 0; i < lines.Count; i++)
            {
                string who = lines[i].personaje;
                if (string.IsNullOrWhiteSpace(who) || string.Equals(who.Trim(), "Habitante", System.StringComparison.OrdinalIgnoreCase))
                    lines[i] = new DialogueLine(personaje, lines[i].texto);
            }
            return lines;
        }
    }
}

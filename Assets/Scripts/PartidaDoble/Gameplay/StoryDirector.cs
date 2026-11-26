using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Narrativa: muestra el diálogo de bienvenida la primera vez que se llega a una isla
    /// y el diálogo de cierre al completarla.
    /// </summary>
    public class StoryDirector : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.IslandEntered += OnIslandEntered;
            GameEvents.IslandCompleted += OnIslandCompleted;
        }

        private void OnDisable()
        {
            GameEvents.IslandEntered -= OnIslandEntered;
            GameEvents.IslandCompleted -= OnIslandCompleted;
        }

        private void OnIslandEntered(IslandConfig isla, bool primeraVez)
        {
            if (!primeraVez || string.IsNullOrEmpty(isla.dialogoBienvenida)) return;
            GameManager.Instance.RunWhenExploring(() => DialogueManager.Instance.PlayFile(isla.dialogoBienvenida));
        }

        private void OnIslandCompleted(IslandConfig isla)
        {
            if (string.IsNullOrEmpty(isla.dialogoCierre)) return;
            GameManager.Instance.RunWhenExploring(() => DialogueManager.Instance.PlayFile(isla.dialogoCierre));
        }
    }
}

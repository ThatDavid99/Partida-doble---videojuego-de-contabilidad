using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Panel de interfaz que se muestra u oculta.</summary>
    public class UIPanel : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;

        public virtual void Show()
        {
            gameObject.SetActive(true);
            OnShown();
        }

        public virtual void Hide()
        {
            gameObject.SetActive(false);
        }

        protected virtual void OnShown() { }
    }
}

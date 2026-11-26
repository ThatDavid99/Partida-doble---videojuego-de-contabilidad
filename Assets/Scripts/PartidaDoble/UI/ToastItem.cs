using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private Image icon;

        private CanvasGroup group;
        public CanvasGroup Group => group != null ? group : (group = GetComponent<CanvasGroup>());

        public void Set(string message, Sprite sprite)
        {
            text.text = message;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.gameObject.SetActive(sprite != null);
            }
            Group.alpha = 0f;
        }
    }
}

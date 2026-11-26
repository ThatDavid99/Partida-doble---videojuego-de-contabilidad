using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    public class BadgeItemView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private CanvasGroup group;

        public void Set(BadgeDefinition badge, bool unlocked)
        {
            icon.sprite = badge.icono;
            icon.enabled = badge.icono != null;
            icon.color = unlocked ? Color.white : new Color(0.25f, 0.2f, 0.18f, 0.6f);
            nameText.text = unlocked ? badge.nombre : $"{badge.nombre} (bloqueada)";
            descriptionText.text = badge.descripcion;
            if (group != null) group.alpha = unlocked ? 1f : 0.75f;
        }
    }
}

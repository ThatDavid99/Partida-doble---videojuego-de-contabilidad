using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    public class ShopItemView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private Button actionButton;
        [SerializeField] private TextMeshProUGUI actionLabel;

        private EmoteItem item;

        public void Bind(EmoteItem e, Action<EmoteItem> onClick)
        {
            item = e;
            icon.sprite = e.icono;
            icon.enabled = e.icono != null;
            nameText.text = e.nombre;
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(() => onClick?.Invoke(item));
        }

        public void Refresh(ShopManager shop, int points)
        {
            bool owned = shop.Owns(item);
            bool equipped = shop.IsEquipped(item);
            costText.text = owned ? "Adquirido" : $"{item.costo} puntos";
            actionLabel.text = equipped ? "Equipado" : owned ? "Equipar" : "Comprar";
            actionButton.interactable = !equipped && (owned || points >= item.costo);
        }
    }
}

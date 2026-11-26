using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Tienda de emoticonos (RF-12).</summary>
    public class ShopView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI pointsText;
        [SerializeField] private Transform grid;
        [SerializeField] private ShopItemView itemTemplate;
        [SerializeField] private Button closeButton;

        private readonly List<ShopItemView> items = new List<ShopItemView>();

        private void Awake()
        {
            closeButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                GameManager.Instance.ReturnToExploration();
            });
        }

        private void OnEnable()
        {
            GameEvents.PointsChanged += OnPointsChanged;
            GameEvents.EmoteEquipped += OnEmoteChanged;
            GameEvents.EmotePurchased += OnEmoteChanged;
        }

        private void OnDisable()
        {
            GameEvents.PointsChanged -= OnPointsChanged;
            GameEvents.EmoteEquipped -= OnEmoteChanged;
            GameEvents.EmotePurchased -= OnEmoteChanged;
        }

        protected override void OnShown()
        {
            if (items.Count == 0) Build();
            Refresh();
        }

        private void Build()
        {
            itemTemplate.gameObject.SetActive(false);
            foreach (var e in PartidaDobleConfig.Instance.emoticonos)
            {
                var view = Instantiate(itemTemplate, grid);
                view.gameObject.SetActive(true);
                view.Bind(e, OnItemClicked);
                items.Add(view);
            }
        }

        private void OnItemClicked(EmoteItem e)
        {
            var shop = ShopManager.Instance;
            if (shop.Owns(e)) { AudioManager.Instance.Play(Sfx.Click); shop.Equip(e); }
            else shop.Buy(e);
            Refresh();
        }

        private void OnPointsChanged(int p) => Refresh();
        private void OnEmoteChanged(EmoteItem e) => Refresh();

        private void Refresh()
        {
            if (ProgressManager.Instance == null || ShopManager.Instance == null) return;
            int points = ProgressManager.Instance.Points;
            pointsText.text = $"Tus puntos: {points}";
            foreach (var v in items) v.Refresh(ShopManager.Instance, points);
        }
    }
}

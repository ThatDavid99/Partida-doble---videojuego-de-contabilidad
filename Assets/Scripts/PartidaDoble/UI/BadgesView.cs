using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Panel de consulta de insignias (RF-13).</summary>
    public class BadgesView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI counterText;
        [SerializeField] private Transform grid;
        [SerializeField] private BadgeItemView itemTemplate;
        [SerializeField] private Button closeButton;

        private readonly List<BadgeItemView> items = new List<BadgeItemView>();

        private void Awake()
        {
            closeButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                GameManager.Instance.ReturnToExploration();
            });
        }

        protected override void OnShown()
        {
            var cfg = PartidaDobleConfig.Instance;
            if (items.Count == 0)
            {
                itemTemplate.gameObject.SetActive(false);
                foreach (var b in cfg.insignias)
                {
                    var v = Instantiate(itemTemplate, grid);
                    v.gameObject.SetActive(true);
                    items.Add(v);
                }
            }

            var owned = SaveManager.Instance.Data.insignias;
            for (int i = 0; i < items.Count && i < cfg.insignias.Count; i++)
                items[i].Set(cfg.insignias[i], owned.Contains(cfg.insignias[i].id));

            int count = cfg.insignias.Count(b => owned.Contains(b.id));
            counterText.text = $"Insignias obtenidas: {count} de {cfg.insignias.Count}";
        }
    }
}

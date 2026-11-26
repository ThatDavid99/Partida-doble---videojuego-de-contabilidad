using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Tutorial con las instrucciones iniciales (RF-02). Se consulta desde el menú principal y la pausa.</summary>
    public class TutorialView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI pageText;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI nextLabel;
        [SerializeField] private Button closeButton;

        private List<TutorialPage> pages;
        private int page;

        private void Awake()
        {
            prevButton.onClick.AddListener(() => Go(page - 1));
            nextButton.onClick.AddListener(() =>
            {
                if (page >= pages.Count - 1) Close();
                else Go(page + 1);
            });
            closeButton.onClick.AddListener(Close);
        }

        protected override void OnShown()
        {
            pages = ContentRepository.LoadTutorial();
            Go(0);
        }

        private void Go(int p)
        {
            AudioManager.Instance.Play(Sfx.Click);
            page = Mathf.Clamp(p, 0, pages.Count - 1);
            titleText.text = pages[page].titulo;
            bodyText.text = pages[page].texto;
            pageText.text = $"{page + 1} / {pages.Count}";
            prevButton.interactable = page > 0;
            nextLabel.text = page >= pages.Count - 1 ? "Comenzar" : "Siguiente";
        }

        private void Close()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPaused && gm.Current is PanelState) gm.ReturnToExploration();
            else Hide();
        }
    }
}

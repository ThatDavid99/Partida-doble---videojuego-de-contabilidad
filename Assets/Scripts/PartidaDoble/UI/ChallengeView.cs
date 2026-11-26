using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Panel del reto: situación contextualizada y pregunta con cuatro opciones (RF-06).</summary>
    public class ChallengeView : UIPanel
    {
        [SerializeField] private GameObject contentPanel;
        [SerializeField] private Image portrait;
        [SerializeField] private TextMeshProUGUI npcNameText;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI situationText;
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private Button[] optionButtons = new Button[4];
        [SerializeField] private TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[4];
        [SerializeField] private Image[] optionBackgrounds = new Image[4];
        [SerializeField] private GameObject optionsRoot;
        [SerializeField] private GameObject briefingRoot;
        [SerializeField] private TextMeshProUGUI briefingText;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject timerRoot;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Transform signParent;
        [SerializeField] private FeedbackSign signTemplate;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color correctColor = new Color(0.62f, 0.9f, 0.55f);
        [SerializeField] private Color incorrectColor = new Color(1f, 0.6f, 0.55f);

        private ComponentPool<FeedbackSign> signPool;
        private FeedbackSign activeSign;

        private void EnsurePool()
        {
            if (signPool == null && signTemplate != null)
                signPool = new ComponentPool<FeedbackSign>(signTemplate, signParent != null ? signParent : transform, 1);
        }

        private void SetHeader(ChallengeData reto, Sprite npcPortrait, string islandName)
        {
            portrait.sprite = npcPortrait;
            portrait.enabled = npcPortrait != null;
            npcNameText.text = string.IsNullOrEmpty(reto.personaje) ? "Habitante" : reto.personaje;
            headerText.text = string.IsNullOrEmpty(reto.zona) ? islandName : $"{islandName} - {reto.zona}";
            situationText.text = reto.situacion;
            questionText.text = reto.pregunta;
        }

        /// <summary>Panel con la situación y la pregunta (se oculta detrás del resultado de una dinámica).</summary>
        private GameObject ContentPanel
        {
            get
            {
                if (contentPanel == null)
                {
                    var t = transform.Find("Panel");
                    if (t != null) contentPanel = t.gameObject;
                }
                return contentPanel;
            }
        }

        private void SetContentVisible(bool visible)
        {
            var panel = ContentPanel;
            if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
        }

        private void SetMode(bool options, bool briefing)
        {
            SetContentVisible(true);
            if (optionsRoot != null) optionsRoot.SetActive(options);
            if (briefingRoot != null) briefingRoot.SetActive(briefing);
        }

        /// <summary>Antes de una dinámica: situación, pregunta e instrucciones, con el botón «¡Comenzar!».</summary>
        public void ShowBriefing(ChallengeData reto, Sprite npcPortrait, string islandName, string instructions, Action onStart)
        {
            Show();
            EnsurePool();
            ReleaseSign();
            SetHeader(reto, npcPortrait, islandName);
            SetMode(false, true);
            briefingText.text = instructions;
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                onStart?.Invoke();
            });
            startButton.Select();
        }

        /// <summary>
        /// Resultado tras una dinámica: solo el fondo oscuro y el letrero de retroalimentación.
        /// El panel de la situación y la pregunta no se muestra, porque la dinámica ya terminó.
        /// </summary>
        public void ShowResultBackdrop(ChallengeData reto)
        {
            Show();
            EnsurePool();
            SetMode(false, false);
            SetContentVisible(false);
        }

        public void ShowChallenge(ChallengeData reto, string[] options, Sprite npcPortrait, string islandName, Action<int> onSelect)
        {
            Show();
            EnsurePool();
            ReleaseSign();
            SetHeader(reto, npcPortrait, islandName);
            SetMode(true, false);

            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool has = options != null && i < options.Length;
                optionButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                int index = i;
                optionLabels[i].text = $"{(char)('A' + i)}. {options[i]}";
                optionBackgrounds[i].color = normalColor;
                optionButtons[i].interactable = true;
                optionButtons[i].onClick.RemoveAllListeners();
                optionButtons[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance.Play(Sfx.Click);
                    onSelect?.Invoke(index);
                });
            }
        }

        public void SetTimer(bool visible, float seconds)
        {
            if (timerRoot != null) timerRoot.SetActive(visible);
            if (!visible || timerText == null) return;
            int s = Mathf.CeilToInt(seconds);
            timerText.text = $"Tiempo: {s / 60:00}:{s % 60:00}";
            timerText.color = s <= 10 ? new Color(0.75f, 0.2f, 0.2f) : new Color(0.55f, 0.36f, 0.27f);
        }

        public void MarkAnswer(int selectedIndex, int correctIndex, bool correct)
        {
            for (int i = 0; i < optionButtons.Length; i++) optionButtons[i].interactable = false;
            if (correctIndex >= 0 && correctIndex < optionBackgrounds.Length && correct)
                optionBackgrounds[correctIndex].color = correctColor;
            if (!correct && selectedIndex >= 0 && selectedIndex < optionBackgrounds.Length)
                optionBackgrounds[selectedIndex].color = incorrectColor;
        }

        public void ShowFeedback(bool correct, string title, string body, string buttonLabel, Action onButton)
        {
            EnsurePool();
            ReleaseSign();
            activeSign = signPool.Get();
            activeSign.Setup(correct, title, body, buttonLabel, () =>
            {
                ReleaseSign();
                onButton?.Invoke();
            });
        }

        private void ReleaseSign()
        {
            if (activeSign == null) return;
            signPool.Release(activeSign);
            activeSign = null;
        }

        public override void Hide()
        {
            ReleaseSign();
            base.Hide();
        }
    }
}

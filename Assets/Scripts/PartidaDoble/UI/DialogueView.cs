using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Cuadro de diálogo con retrato, nombre, texto, botón para cerrar y opciones Aceptar/Rechazar.</summary>
    public class DialogueView : UIPanel
    {
        [SerializeField] private Image portrait;
        [SerializeField] private GameObject namePlate;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject choiceGroup;
        [SerializeField] private Button acceptButton;
        [SerializeField] private TextMeshProUGUI acceptLabel;
        [SerializeField] private Button rejectButton;
        [SerializeField] private TextMeshProUGUI rejectLabel;
        [SerializeField] private float charsPerSecond = 70f;

        private Coroutine typing;
        public bool IsTyping => typing != null;

        public void Bind(Action advance, Action cancel)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(() => advance?.Invoke());
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => cancel?.Invoke());
        }

        public void SetLine(string speaker, Sprite sprite, string text)
        {
            choiceGroup.SetActive(false);
            continueButton.gameObject.SetActive(true);
            SetSpeaker(speaker, sprite);
            StartTyping(text);
        }

        public void ShowChoice(string speaker, Sprite sprite, string text, string accept, string reject, Action onAccept, Action onReject)
        {
            SetSpeaker(speaker, sprite);
            StopTyping();
            bodyText.text = text;
            bodyText.maxVisibleCharacters = int.MaxValue;

            continueButton.gameObject.SetActive(false);
            choiceGroup.SetActive(true);
            acceptLabel.text = accept;
            rejectLabel.text = reject;
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(() => { AudioManager.Instance.Play(Sfx.Click); onAccept?.Invoke(); });
            rejectButton.onClick.RemoveAllListeners();
            rejectButton.onClick.AddListener(() => { AudioManager.Instance.Play(Sfx.Click); onReject?.Invoke(); });
        }

        private void SetSpeaker(string speaker, Sprite sprite)
        {
            bool hasName = !string.IsNullOrEmpty(speaker);
            if (namePlate != null) namePlate.SetActive(hasName);
            nameText.text = speaker;
            portrait.sprite = sprite;
            portrait.enabled = sprite != null;
        }

        private void StartTyping(string text)
        {
            StopTyping();
            bodyText.text = text;
            bodyText.maxVisibleCharacters = 0;
            if (gameObject.activeInHierarchy) typing = StartCoroutine(TypeRoutine());
            else bodyText.maxVisibleCharacters = int.MaxValue;
        }

        private IEnumerator TypeRoutine()
        {
            bodyText.ForceMeshUpdate();
            int total = bodyText.textInfo.characterCount;
            float shown = 0f;
            while (shown < total)
            {
                shown += charsPerSecond * Time.unscaledDeltaTime;
                bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
            bodyText.maxVisibleCharacters = int.MaxValue;
            typing = null;
        }

        public void CompleteTyping()
        {
            StopTyping();
            bodyText.maxVisibleCharacters = int.MaxValue;
        }

        private void StopTyping()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
        }

        public override void Hide()
        {
            StopTyping();
            base.Hide();
        }
    }
}

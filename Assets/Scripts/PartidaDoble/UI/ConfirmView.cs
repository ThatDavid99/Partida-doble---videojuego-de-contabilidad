using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Cuadro de confirmación (p. ej. antes de reemplazar una partida guardada).</summary>
    public class ConfirmView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TextMeshProUGUI confirmLabel;
        [SerializeField] private Button cancelButton;

        public void Ask(string message, string confirmText, Action onConfirm, Action onCancel = null)
        {
            messageText.text = message;
            confirmLabel.text = confirmText;
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                Hide();
                onConfirm?.Invoke();
            });
            cancelButton.onClick.RemoveAllListeners();
            cancelButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                Hide();
                onCancel?.Invoke();
            });
            Show();
            cancelButton.Select();
        }
    }
}

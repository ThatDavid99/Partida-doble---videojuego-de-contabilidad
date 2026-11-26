using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Aviso con dos botones usado en las dinámicas (p. ej. «¿Atrapar a este pollo?»).</summary>
    public class DynamicPromptView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private Button acceptButton;
        [SerializeField] private TextMeshProUGUI acceptLabel;
        [SerializeField] private Button rejectButton;
        [SerializeField] private TextMeshProUGUI rejectLabel;

        public void Ask(string title, string body, string accept, string reject, Action onAccept, Action onReject)
        {
            Show();
            titleText.text = title;
            bodyText.text = body;
            acceptLabel.text = accept;
            rejectLabel.text = reject;
            acceptButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(() => { AudioManager.Instance.Play(Sfx.Click); Hide(); onAccept?.Invoke(); });
            rejectButton.onClick.RemoveAllListeners();
            rejectButton.onClick.AddListener(() => { AudioManager.Instance.Play(Sfx.Click); Hide(); onReject?.Invoke(); });
            rejectButton.Select();
        }
    }
}

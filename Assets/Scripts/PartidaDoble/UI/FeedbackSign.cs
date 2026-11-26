using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Letrero de retroalimentación que aparece tras cada respuesta. Se reutiliza mediante un pool.</summary>
    public class FeedbackSign : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Sprite correctIcon;
        [SerializeField] private Sprite incorrectIcon;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI buttonLabel;
        [SerializeField] private Color correctColor = new Color(0.33f, 0.55f, 0.27f);
        [SerializeField] private Color incorrectColor = new Color(0.7f, 0.27f, 0.25f);

        public void Setup(bool correct, string title, string body, string label, Action onClick)
        {
            icon.sprite = correct ? correctIcon : incorrectIcon;
            icon.enabled = icon.sprite != null;
            titleText.text = title;
            titleText.color = correct ? correctColor : incorrectColor;
            bodyText.text = body;
            buttonLabel.text = label;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                onClick?.Invoke();
            });
            button.Select();
        }
    }
}

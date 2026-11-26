using TMPro;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Barra superior durante las dinámicas en el mapa: pregunta, indicación y tiempo.</summary>
    public class DynamicHUDView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private GameObject timerRoot;
        [SerializeField] private TextMeshProUGUI timerText;

        public void ShowFor(ChallengeData reto, string hint)
        {
            Show();
            questionText.text = reto.pregunta;
            hintText.text = hint;
        }

        public void SetHint(string hint) => hintText.text = hint;

        public void SetTimer(bool visible, float seconds)
        {
            if (timerRoot != null) timerRoot.SetActive(visible);
            if (!visible || timerText == null) return;
            int s = Mathf.CeilToInt(seconds);
            timerText.text = $"{s / 60:00}:{s % 60:00}";
            timerText.color = s <= 10 ? new Color(0.75f, 0.2f, 0.2f) : new Color(0.42f, 0.26f, 0.2f);
        }
    }
}

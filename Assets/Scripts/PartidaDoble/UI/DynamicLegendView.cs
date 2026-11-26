using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Leyenda lateral de las dinámicas en el mapa: relaciona cada color u objeto con una respuesta.
    /// </summary>
    public class DynamicLegendView : UIPanel
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private GameObject[] rows = new GameObject[4];
        [SerializeField] private Image[] icons = new Image[4];
        [SerializeField] private TextMeshProUGUI[] texts = new TextMeshProUGUI[4];
        [SerializeField] private TextMeshProUGUI[] counters = new TextMeshProUGUI[4];

        public void ShowLegend(string title, string[] options, Sprite[] sprites, Color[] colors)
        {
            Show();
            titleText.text = title;
            for (int i = 0; i < rows.Length; i++)
            {
                bool has = options != null && i < options.Length;
                rows[i].SetActive(has);
                if (!has) continue;
                texts[i].text = options[i];
                var sprite = sprites != null && i < sprites.Length ? sprites[i] : null;
                icons[i].sprite = sprite;
                icons[i].color = colors != null && i < colors.Length ? colors[i] : Color.white;
                icons[i].preserveAspect = true;
                SetCounter(i, "");
            }
        }

        public void SetCounter(int row, string text)
        {
            if (row < 0 || row >= counters.Length || counters[row] == null) return;
            counters[row].text = text;
        }
    }
}

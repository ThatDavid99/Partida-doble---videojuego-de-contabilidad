using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Memoria: ocho cartas boca abajo esconden las cuatro respuestas, cada una dos veces.
    /// El usuario encuentra todas las parejas y luego hace clic en la respuesta correcta.
    /// </summary>
    public class MemoriaDynamic : ScreenDynamic
    {
        [SerializeField] private Button[] cards = new Button[8];
        [SerializeField] private TextMeshProUGUI[] labels = new TextMeshProUGUI[8];
        [SerializeField] private Color backColor = new Color(0.78f, 0.6f, 0.45f);
        [SerializeField] private float mismatchDelay = 0.9f;

        private int[] optionOfCard;
        private bool[] matched;
        private int first = -1;
        private int pairsFound;
        private int pairsTotal;
        private bool busy;
        private bool choosing;

        public override string Id => "memoria";

        public override string Instructions(ChallengeData reto) =>
            "Cada respuesta está escondida en dos cartas. Voltéalas de dos en dos para encontrar todas las parejas. " +
            "Cuando las encuentres todas, haz clic en la carta de la respuesta correcta.";

        protected override void Setup()
        {
            int n = Mathf.Min(Ctx.options.Length, cards.Length / 2);
            pairsTotal = n;
            pairsFound = 0;
            first = -1;
            busy = false;
            choosing = false;

            optionOfCard = new int[cards.Length];
            matched = new bool[cards.Length];
            for (int i = 0; i < cards.Length; i++) optionOfCard[i] = i < n * 2 ? i / 2 : -1;
            for (int i = n * 2 - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (optionOfCard[i], optionOfCard[j]) = (optionOfCard[j], optionOfCard[i]);
            }

            for (int i = 0; i < cards.Length; i++)
            {
                int idx = i;
                bool has = optionOfCard[i] >= 0;
                cards[i].gameObject.SetActive(has);
                cards[i].onClick.RemoveAllListeners();
                cards[i].onClick.AddListener(() => Click(idx));
                cards[i].interactable = true;
                if (has) Face(i, false);
            }
            UpdateStatus();
        }

        private void Face(int card, bool up)
        {
            int opt = optionOfCard[card];
            labels[card].text = up ? Ctx.options[opt] : "?";
            labels[card].enableAutoSizing = up;
            labels[card].fontSize = up ? 26 : 70;
            cards[card].image.color = up ? OptionColors[opt % OptionColors.Length] : backColor;
        }

        private void UpdateStatus()
        {
            SetStatus(choosing
                ? "¡Encontraste todas las parejas! Ahora haz clic en la respuesta correcta"
                : $"Parejas encontradas: {pairsFound} de {pairsTotal}");
        }

        private void Click(int card)
        {
            if (!Active || busy) return;

            if (choosing)
            {
                if (!matched[card]) return;
                Choose(optionOfCard[card]);
                return;
            }

            if (matched[card] || card == first) return;
            AudioManager.Instance.Play(Sfx.Click);
            Face(card, true);

            if (first < 0)
            {
                first = card;
                return;
            }

            int a = first;
            first = -1;
            if (optionOfCard[a] == optionOfCard[card])
            {
                matched[a] = matched[card] = true;
                pairsFound++;
                if (pairsFound >= pairsTotal) choosing = true;
                UpdateStatus();
            }
            else
            {
                StartCoroutine(HideAfter(a, card));
            }
        }

        private IEnumerator HideAfter(int a, int b)
        {
            busy = true;
            float t = 0f;
            while (t < mismatchDelay)
            {
                if (Active) t += Time.deltaTime;
                yield return null;
            }
            Face(a, false);
            Face(b, false);
            busy = false;
        }
    }
}

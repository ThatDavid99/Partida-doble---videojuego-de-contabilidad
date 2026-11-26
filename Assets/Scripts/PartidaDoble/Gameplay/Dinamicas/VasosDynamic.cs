using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Cartas revueltas: las cuatro respuestas se muestran unos segundos, se voltean y se
    /// mezclan. El usuario sigue con la vista la carta correcta y hace clic en ella.
    /// </summary>
    public class VasosDynamic : ScreenDynamic
    {
        [SerializeField] private Button[] cards = new Button[4];
        [SerializeField] private TextMeshProUGUI[] labels = new TextMeshProUGUI[4];
        [SerializeField] private float memorizeTime = 4f;
        [SerializeField] private int swaps = 6;
        [SerializeField] private float swapTime = 0.55f;
        [SerializeField] private Color backColor = new Color(0.78f, 0.6f, 0.45f);

        private Vector2[] slots;
        private int[] slotOfCard;
        private bool canPick;

        public override string Id => "vasos";

        public override string Instructions(ChallengeData reto) =>
            "Observa dónde queda cada respuesta: las cartas se voltearán y se mezclarán. " +
            "Sigue con la vista la carta de la respuesta correcta y haz clic en ella cuando terminen de moverse.";

        protected override void Awake()
        {
            base.Awake();
            CacheSlots();
        }

        private void CacheSlots()
        {
            if (slots != null) return;
            slots = new Vector2[cards.Length];
            for (int i = 0; i < cards.Length; i++) slots[i] = ((RectTransform)cards[i].transform).anchoredPosition;
        }

        protected override void Setup()
        {
            CacheSlots();
            canPick = false;
            slotOfCard = new int[cards.Length];
            int n = Mathf.Min(Ctx.options.Length, cards.Length);
            for (int i = 0; i < cards.Length; i++)
            {
                int idx = i;
                slotOfCard[i] = i;
                cards[i].gameObject.SetActive(i < n);
                ((RectTransform)cards[i].transform).anchoredPosition = slots[i];
                cards[i].onClick.RemoveAllListeners();
                cards[i].onClick.AddListener(() => Click(idx));
                cards[i].interactable = false;
                ShowFace(i, true);
            }
            StartCoroutine(Run(n));
        }

        private void ShowFace(int card, bool faceUp)
        {
            labels[card].text = faceUp ? Ctx.options[card] : "?";
            labels[card].enableAutoSizing = faceUp;
            labels[card].fontSize = faceUp ? 30 : 80;
            cards[card].image.color = faceUp ? OptionColors[card % OptionColors.Length] : backColor;
        }

        private IEnumerator Run(int n)
        {
            for (float left = memorizeTime; left > 0f;)
            {
                SetStatus($"Memoriza las cartas… {Mathf.CeilToInt(left)}");
                if (Active) left -= Time.deltaTime;
                yield return null;
            }
            for (int i = 0; i < n; i++) ShowFace(i, false);
            SetStatus("¡Sigue la carta correcta!");
            yield return Wait(0.5f);

            for (int s = 0; s < swaps; s++)
            {
                int a = Random.Range(0, n);
                int b = (a + Random.Range(1, n)) % n;
                yield return Swap(a, b, Mathf.Max(0.35f, swapTime - s * 0.02f));
            }

            canPick = true;
            for (int i = 0; i < n; i++) cards[i].interactable = true;
            SetStatus("Haz clic en la carta de la respuesta correcta");
        }

        private IEnumerator Swap(int a, int b, float duration)
        {
            var ra = (RectTransform)cards[a].transform;
            var rb = (RectTransform)cards[b].transform;
            Vector2 pa = slots[slotOfCard[a]], pb = slots[slotOfCard[b]];
            float t = 0f;
            while (t < duration)
            {
                if (Active) t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                float arc = Mathf.Sin(k * Mathf.PI) * 90f;
                ra.anchoredPosition = Vector2.Lerp(pa, pb, k) + Vector2.up * arc;
                rb.anchoredPosition = Vector2.Lerp(pb, pa, k) - Vector2.up * arc;
                yield return null;
            }
            (slotOfCard[a], slotOfCard[b]) = (slotOfCard[b], slotOfCard[a]);
            ra.anchoredPosition = slots[slotOfCard[a]];
            rb.anchoredPosition = slots[slotOfCard[b]];
        }

        private void Click(int card)
        {
            if (!canPick || !Active) return;
            canPick = false;
            foreach (var c in cards) c.interactable = false;
            ShowFace(card, true);
            StartCoroutine(ChooseAfter(card));
        }

        private IEnumerator ChooseAfter(int card)
        {
            SetStatus($"Elegiste: {Ctx.options[card]}");
            yield return Wait(0.9f);
            Choose(card);
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (Active) t += Time.deltaTime;
                yield return null;
            }
        }
    }
}

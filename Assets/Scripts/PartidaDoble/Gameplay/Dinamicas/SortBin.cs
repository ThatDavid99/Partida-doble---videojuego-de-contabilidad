using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Cajón del archivador en la dinámica de clasificación. Se ilumina y crece un poco cuando
    /// se le acerca la ficha, y recibe la ficha al soltarla encima.
    /// </summary>
    public class SortBin : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Image background;
        [SerializeField] private Color highlight = new Color(1f, 0.86f, 0.62f);

        private static readonly Color Wood = new Color(0.86f, 0.64f, 0.44f);

        private int index;
        private SortDynamic owner;
        private bool hovered;
        private bool decorated;
        private float bump;

        public int Index => index;
        public TextMeshProUGUI Label => label;
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>True si el usuario tiene la ficha encima de este cajón.</summary>
        public bool Hovered => hovered;

        public void Setup(int index, string text, SortDynamic owner)
        {
            this.index = index;
            this.owner = owner;
            label.text = text;
            hovered = false;
            bump = 0f;
            Decorate();
            if (background != null) background.color = Wood;
            transform.localScale = Vector3.one;
        }

        /// <summary>Da al casillero el aspecto de un cajón de archivador (se hace una sola vez).</summary>
        private void Decorate()
        {
            if (decorated || background == null || label == null) return;
            decorated = true;

            var inner = transform.Find("Fondo");
            if (inner != null && inner.TryGetComponent<Image>(out var innerImg))
                innerImg.color = new Color(0.42f, 0.25f, 0.15f, 0.22f);

            // Etiqueta de papel con el texto de la respuesta
            var tag = new GameObject("Etiqueta", typeof(RectTransform), typeof(Image));
            tag.transform.SetParent(transform, false);
            var tagRt = (RectTransform)tag.transform;
            tagRt.anchorMin = new Vector2(0f, 0.3f);
            tagRt.anchorMax = new Vector2(1f, 1f);
            tagRt.offsetMin = new Vector2(26f, 6f);
            tagRt.offsetMax = new Vector2(-26f, -26f);
            var tagImg = tag.GetComponent<Image>();
            tagImg.sprite = background.sprite;
            tagImg.type = background.type;
            tagImg.color = new Color(1f, 0.97f, 0.88f);
            tagImg.raycastTarget = false;
            tag.transform.SetSiblingIndex(label.transform.GetSiblingIndex());

            label.transform.SetParent(tag.transform, false);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(16f, 10f);
            lrt.offsetMax = new Vector2(-16f, -10f);
            label.raycastTarget = false;

            // Tirador del cajón
            var handle = new GameObject("Tirador", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(transform, false);
            var hrt = (RectTransform)handle.transform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
            hrt.pivot = new Vector2(0.5f, 0.5f);
            hrt.anchoredPosition = new Vector2(0f, 58f);
            hrt.sizeDelta = new Vector2(120f, 26f);
            var himg = handle.GetComponent<Image>();
            himg.sprite = background.sprite;
            himg.type = background.type;
            himg.color = new Color(0.45f, 0.29f, 0.19f);
            himg.raycastTarget = false;

            // Letra del cajón
            var letter = new GameObject("Letra", typeof(RectTransform), typeof(TextMeshProUGUI));
            letter.transform.SetParent(transform, false);
            var letRt = (RectTransform)letter.transform;
            letRt.anchorMin = letRt.anchorMax = new Vector2(0.5f, 0f);
            letRt.anchoredPosition = new Vector2(0f, 26f);
            letRt.sizeDelta = new Vector2(120f, 30f);
            var letTxt = letter.GetComponent<TextMeshProUGUI>();
            letTxt.font = label.font;
            letTxt.fontSize = 22;
            letTxt.alignment = TextAlignmentOptions.Center;
            letTxt.color = new Color(0.36f, 0.2f, 0.15f);
            letTxt.raycastTarget = false;
            letTxt.text = $"Cajón {(char)('A' + transform.GetSiblingIndex())}";
        }

        /// <summary>Pequeño salto del cajón (al recibir la ficha o al moverse).</summary>
        public void Bump(float amount = 0.12f) => bump = amount;

        private void Update()
        {
            float dt = Time.deltaTime;
            bump = Mathf.MoveTowards(bump, 0f, dt * 0.5f);
            float target = (hovered ? 1.07f : 1f) + bump;
            float s = Mathf.Lerp(transform.localScale.x, target, dt * 14f);
            transform.localScale = new Vector3(s, s, 1f);
            if (background != null)
                background.color = Color.Lerp(background.color, hovered ? highlight : Wood, dt * 12f);
        }

        public void OnDrop(PointerEventData e)
        {
            hovered = false;
            if (e.pointerDrag == null || !e.pointerDrag.TryGetComponent<SortCard>(out var card) || !card.Dragging) return;
            owner?.Drop(index);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!e.dragging || e.pointerDrag == null || e.pointerDrag.GetComponent<SortCard>() == null) return;
            hovered = true;
            AudioManager.Instance.Play(Sfx.Click);
        }

        public void OnPointerExit(PointerEventData e) => hovered = false;

        public void ClearHover() => hovered = false;

        private void OnDisable() => hovered = false;
    }
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PartidaDoble
{
    /// <summary>
    /// Ficha (expediente) que se arrastra en la dinámica de clasificación.
    /// Flota mientras espera, se levanta al pasar el ratón, se inclina al arrastrarla
    /// y vuelve a su sitio con un rebote si se suelta fuera de un cajón.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SortCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform rt;
        private CanvasGroup group;
        private Canvas canvas;
        private Vector2 startPos;
        private bool initialized;

        private bool hover;
        private bool atHome = true;
        private bool claimed;
        private float tilt;
        private float targetTilt;
        private Coroutine anim;

        /// <summary>Si es false no se puede agarrar (presentación, confirmación, archivado).</summary>
        public bool Interactable { get; set; } = true;
        public bool Dragging { get; private set; }
        public bool Animating => anim != null;
        public Vector2 StartPos { get { Init(); return startPos; } }
        public RectTransform Rect { get { Init(); return rt; } }
        public CanvasGroup Group { get { Init(); return group; } }

        /// <summary>Se llama al empezar (true) y al terminar (false) de arrastrar.</summary>
        public event Action<bool> DragStateChanged;

        private void Init()
        {
            if (initialized) return;
            rt = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            canvas = GetComponentInParent<Canvas>();
            startPos = rt.anchoredPosition;
            initialized = true;
        }

        /// <summary>Coloca la ficha en su lugar al instante.</summary>
        public void ResetPosition()
        {
            Init();
            StopAnim();
            rt.anchoredPosition = startPos;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            Dragging = false;
            claimed = false;
            atHome = true;
            tilt = targetTilt = 0f;
        }

        /// <summary>Un cajón recibió la ficha: no debe volver sola a su lugar.</summary>
        public void Claim() => claimed = true;

        /// <summary>Vuelve a su lugar con un pequeño rebote.</summary>
        public void ReturnHome()
        {
            Init();
            claimed = false;
            group.blocksRaycasts = true;
            Play(AnimateTo(startPos, 0.4f, 1f, 0f, 1f, true), () => atHome = true);
        }

        /// <summary>Animación genérica de posición, escala, giro y transparencia.</summary>
        public IEnumerator AnimateTo(Vector2 pos, float duration, float scale, float rotation, float alpha, bool overshoot = false)
        {
            Init();
            atHome = false;
            Vector2 p0 = rt.anchoredPosition;
            float s0 = rt.localScale.x;
            float r0 = rt.localEulerAngles.z;
            if (r0 > 180f) r0 -= 360f;
            float a0 = group.alpha;
            float t = 0f;
            while (t < duration)
            {
                if (!Paused) t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                float e = overshoot ? EaseOutBack(k) : 1f - (1f - k) * (1f - k);
                rt.anchoredPosition = Vector2.LerpUnclamped(p0, pos, e);
                float s = Mathf.LerpUnclamped(s0, scale, e);
                rt.localScale = new Vector3(s, s, 1f);
                rt.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(r0, rotation, k));
                group.alpha = Mathf.Lerp(a0, alpha, k);
                yield return null;
            }
            rt.anchoredPosition = pos;
            rt.localScale = new Vector3(scale, scale, 1f);
            rt.localRotation = Quaternion.Euler(0, 0, rotation);
            group.alpha = alpha;
        }

        /// <summary>Reproduce una animación propia de la ficha (cancela la anterior).</summary>
        public void Play(IEnumerator routine, Action onDone = null)
        {
            Init();
            StopAnim();
            if (!gameObject.activeInHierarchy) return;
            anim = StartCoroutine(Wrap(routine, onDone));
        }

        private IEnumerator Wrap(IEnumerator routine, Action onDone)
        {
            yield return routine;
            anim = null;
            onDone?.Invoke();
        }

        private void StopAnim()
        {
            if (anim != null) StopCoroutine(anim);
            anim = null;
        }

        private static bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private void OnDisable()
        {
            StopAnim();
            Dragging = false;
        }

        private void Update()
        {
            if (!initialized || Animating || Paused) return;
            float dt = Time.deltaTime;

            if (Dragging)
            {
                targetTilt = Mathf.Lerp(targetTilt, 0f, dt * 6f);
                tilt = Mathf.Lerp(tilt, targetTilt, dt * 14f);
                rt.localRotation = Quaternion.Euler(0, 0, tilt);
                float s = Mathf.Lerp(rt.localScale.x, 1.1f, dt * 14f);
                rt.localScale = new Vector3(s, s, 1f);
                return;
            }

            tilt = Mathf.Lerp(tilt, 0f, dt * 10f);
            rt.localRotation = Quaternion.Euler(0, 0, tilt);
            float target = hover && Interactable ? 1.06f : 1f;
            float sc = Mathf.Lerp(rt.localScale.x, target, dt * 12f);
            rt.localScale = new Vector3(sc, sc, 1f);

            // Flota suavemente mientras espera en su lugar.
            if (atHome && Interactable)
                rt.anchoredPosition = startPos + Vector2.up * Mathf.Sin(Time.time * 2.2f) * 6f;
        }

        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) => hover = false;

        public void OnBeginDrag(PointerEventData e)
        {
            Init();
            if (!Interactable || Animating || Paused)
            {
                e.pointerDrag = null; // cancela el arrastre
                return;
            }
            Dragging = true;
            atHome = false;
            claimed = false;
            group.blocksRaycasts = false; // deja pasar el puntero hacia los cajones
            rt.SetAsLastSibling();
            DragStateChanged?.Invoke(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Dragging) return;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            rt.anchoredPosition += e.delta / scale;
            targetTilt = Mathf.Clamp(-e.delta.x * 0.9f, -14f, 14f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!Dragging) return;
            Dragging = false;
            group.blocksRaycasts = true;
            DragStateChanged?.Invoke(false);
            // Si no cayó en un cajón, vuelve a su lugar.
            if (!claimed && gameObject.activeInHierarchy) ReturnHome();
        }
    }
}

using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Fondo del menú principal: una vista del archipiélago que se desplaza muy despacio
    /// (y se acerca y aleja levemente) para dar vida a la pantalla sin distraer.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MenuBackground : MonoBehaviour
    {
        [SerializeField] private Vector2 amplitude = new Vector2(60f, 30f);
        [SerializeField] private Vector2 period = new Vector2(46f, 33f);
        [SerializeField] private float baseScale = 1.1f;
        [SerializeField] private float zoomAmplitude = 0.025f;
        [SerializeField] private float zoomPeriod = 58f;

        private RectTransform rt;
        private Vector2 origin;

        private void Awake()
        {
            rt = (RectTransform)transform;
            origin = rt.anchoredPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float x = Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, period.x)) * amplitude.x;
            float y = Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, period.y) + 1.3f) * amplitude.y;
            rt.anchoredPosition = origin + new Vector2(x, y);
            float s = baseScale + Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, zoomPeriod)) * zoomAmplitude;
            rt.localScale = new Vector3(s, s, 1f);
        }
    }
}

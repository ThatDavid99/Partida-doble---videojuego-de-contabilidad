using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Notificaciones breves (insignias, islas habilitadas, avisos). Los letreros se
    /// reutilizan mediante un pool.
    /// </summary>
    public class ToastView : MonoBehaviour
    {
        [SerializeField] private ToastItem template;
        [SerializeField] private Transform container;
        [SerializeField] private float duration = 3f;
        [SerializeField] private int maxVisible = 3;

        private ComponentPool<ToastItem> pool;
        private readonly List<ToastItem> visible = new List<ToastItem>();

        private void Awake()
        {
            pool = new ComponentPool<ToastItem>(template, container != null ? container : transform, 2);
        }

        private void OnEnable()
        {
            GameEvents.Notification += OnNotification;
            GameEvents.BadgeUnlocked += OnBadge;
            GameEvents.IslandUnlocked += OnIslandUnlocked;
            GameEvents.IslandEntered += OnIslandEntered;
        }

        private void OnDisable()
        {
            GameEvents.Notification -= OnNotification;
            GameEvents.BadgeUnlocked -= OnBadge;
            GameEvents.IslandUnlocked -= OnIslandUnlocked;
            GameEvents.IslandEntered -= OnIslandEntered;
        }

        private void OnNotification(string msg) => Show(msg, null);

        private void OnBadge(BadgeDefinition b)
        {
            AudioManager.Instance.Play(Sfx.Badge);
            Show($"¡Nueva insignia: {b.nombre}!", b.icono);
        }

        private void OnIslandUnlocked(IslandConfig isla)
        {
            if (isla.EsIslaBase) return;
            AudioManager.Instance.Play(Sfx.Unlock);
            Show($"¡Se habilitó la {isla.nombre}!", null);
        }

        private void OnIslandEntered(IslandConfig isla, bool first)
        {
            // Si hay un panel abierto (p. ej. el tutorial), el nombre de la isla se muestra al cerrarlo.
            var gm = GameManager.Instance;
            if (gm != null && !(gm.Current is ExplorationState)) gm.RunWhenExploring(() => Show(isla.nombre, null));
            else Show(isla.nombre, null);
        }

        public void Show(string message, Sprite icon)
        {
            if (pool == null) return;
            while (visible.Count >= maxVisible) Release(visible[0]);
            var item = pool.Get();
            item.Set(message, icon);
            visible.Add(item);
            StartCoroutine(Lifetime(item));
        }

        private IEnumerator Lifetime(ToastItem item)
        {
            for (float t = 0; t < 0.2f; t += Time.unscaledDeltaTime) { item.Group.alpha = t / 0.2f; yield return null; }
            item.Group.alpha = 1f;
            yield return new WaitForSecondsRealtime(duration);
            for (float t = 0; t < 0.4f && visible.Contains(item); t += Time.unscaledDeltaTime) { item.Group.alpha = 1f - t / 0.4f; yield return null; }
            Release(item);
        }

        private void Release(ToastItem item)
        {
            if (!visible.Remove(item)) return;
            pool.Release(item);
        }
    }
}

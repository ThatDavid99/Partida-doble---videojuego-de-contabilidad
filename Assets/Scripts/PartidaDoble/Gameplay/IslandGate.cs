using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Bloquea el acceso a una isla mientras no esté habilitada (RF-04). Los bloqueos son
    /// colisionadores (por ejemplo en un puente); si se coloca en un muelle, el bote no deja
    /// desembarcar en él.
    /// </summary>
    public class IslandGate : MonoBehaviour
    {
        public string islaId;
        [SerializeField] private Collider2D[] bloqueos = new Collider2D[0];
        [SerializeField] private GameObject[] visualesBloqueo = new GameObject[0];

        public bool IsLocked => ProgressManager.Instance != null && !ProgressManager.Instance.IsIslandUnlocked(islaId);

        public string LockedMessage
        {
            get
            {
                var cfg = PartidaDobleConfig.Instance;
                var isla = cfg.GetIsland(islaId);
                if (isla == null) return "Este camino está bloqueado.";
                var prev = cfg.GetPreviousIsland(isla);
                return prev != null
                    ? $"La {isla.nombre} está bloqueada. Completa todos los retos de la {prev.nombre}."
                    : $"La {isla.nombre} está bloqueada.";
            }
        }

        private void OnEnable() => GameEvents.IslandUnlocked += OnUnlocked;
        private void OnDisable() => GameEvents.IslandUnlocked -= OnUnlocked;
        private void Start() => Refresh();
        private void OnUnlocked(IslandConfig isla) => Refresh();

        public void Refresh()
        {
            bool locked = IsLocked;
            foreach (var c in bloqueos) if (c != null) c.enabled = locked;
            foreach (var v in visualesBloqueo) if (v != null) v.SetActive(locked);
        }

        public void NotifyBlocked()
        {
            if (IsLocked) GameEvents.Notify(LockedMessage);
        }
    }
}

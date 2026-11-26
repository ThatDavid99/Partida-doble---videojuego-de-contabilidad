using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Zona que cubre una isla: registra el cambio de isla (punto de guardado).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class IslandZone : MonoBehaviour
    {
        public string islaId;

        private Collider2D zone;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other) => Check(other);

        // Al desembarcar el personaje ya está dentro de la zona (entró estando en el bote) y no
        // se produce un nuevo OnTriggerEnter2D; por eso también se revisa mientras permanece en ella.
        private void OnTriggerStay2D(Collider2D other) => Check(other);

        private void Check(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            var pm = other.GetComponentInParent<PlayerMovement>();
            if (pm == null || !pm.enabled) return; // en el bote no se cambia de isla hasta desembarcar
            var pmgr = ProgressManager.Instance;
            if (pmgr == null || (pmgr.CurrentIsland != null && pmgr.CurrentIsland.id == islaId)) return;
            // Cuenta la posición del personaje (no todo su colisionador): así, en el límite entre
            // dos zonas (por ejemplo sobre un puente), solo una de ellas lo reclama.
            if (zone == null) zone = GetComponent<Collider2D>();
            if (!zone.OverlapPoint(pm.transform.position)) return;
            pmgr.EnterIsland(islaId);
        }

    }
}

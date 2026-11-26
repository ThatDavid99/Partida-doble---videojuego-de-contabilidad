using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Se coloca junto a un colisionador de bloqueo para avisar al usuario cuando choca con él.</summary>
    public class GateBlocker : MonoBehaviour
    {
        [SerializeField] private IslandGate gate;
        private float lastNotice = -10f;

        private void OnCollisionEnter2D(Collision2D col)
        {
            if (gate == null || !col.collider.CompareTag("Player")) return;
            if (Time.time - lastNotice < 2f) return;
            lastNotice = Time.time;
            gate.NotifyBlocked();
        }
    }
}

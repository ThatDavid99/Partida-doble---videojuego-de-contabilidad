using System.Linq;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Gestor de puntos y avance. Reacciona al evento de reto resuelto (Observer):
    /// suma la cantidad fija de puntos, actualiza el porcentaje de avance y habilita
    /// la isla siguiente cuando se completan todos los retos de la anterior.
    /// </summary>
    public class ProgressManager : MonoBehaviour
    {
        public static ProgressManager Instance { get; private set; }

        [SerializeField] private PlayerMovement player;
        [SerializeField] private Transform boat;

        private SaveData D => SaveManager.Instance.Data;
        private PartidaDobleConfig Cfg => PartidaDobleConfig.Instance;

        public int Points => D.puntos;
        public int TotalChallenges => Cfg.islas.Where(i => i != null).Sum(i => i.retos.Length);
        public int CompletedChallenges => Cfg.islas.Where(i => i != null).SelectMany(i => i.retos).Count(IsChallengeCompleted);

        public float ProgressPercent
        {
            get
            {
                int total = TotalChallenges;
                return total == 0 ? 0f : 100f * CompletedChallenges / total;
            }
        }

        public IslandConfig CurrentIsland => Cfg.GetIsland(D.islaActual);

        private void Awake()
        {
            Instance = this;
            if (player == null) player = FindAnyObjectByType<PlayerMovement>();
        }

        private void OnEnable() => GameEvents.ChallengeSolved += OnChallengeSolved;
        private void OnDisable() => GameEvents.ChallengeSolved -= OnChallengeSolved;

        public void Initialize(bool isNewGame)
        {
            RefreshUnlocks(false);

            if (!isNewGame && D.tienePosicion && player != null)
                player.transform.position = new Vector3(D.posX, D.posY, player.transform.position.z);
            if (!isNewGame && D.tieneBote && boat != null)
                boat.position = new Vector3(D.boteX, D.boteY, boat.position.z);

            GameEvents.RaisePointsChanged(D.puntos);
            GameEvents.RaiseProgressChanged(ProgressPercent);
        }

        // ---------- Consultas ----------

        public bool IsChallengeCompleted(string id) => D.retosCompletados.Contains(id);

        public bool IsIslandComplete(IslandConfig isla) =>
            isla != null && isla.retos.All(IsChallengeCompleted);

        /// <summary>Una isla está habilitada cuando todas las islas anteriores están completas (RF-04).</summary>
        public bool IsIslandUnlocked(string islaId)
        {
            var isla = Cfg.GetIsland(islaId);
            if (isla == null) return true;
            return Cfg.IslasOrdenadas.Where(i => i.orden < isla.orden).All(IsIslandComplete);
        }

        public bool IslandHadMistakes(string islaId) => D.islasConErrores.Contains(islaId);

        // ---------- Cambios ----------

        private void OnChallengeSolved(ChallengeData reto, bool sinErrores)
        {
            if (reto == null || IsChallengeCompleted(reto.id)) return;

            D.retosCompletados.Add(reto.id);
            D.puntos += ContentRepository.PointsPerChallenge; // cantidad fija, sin descuentos (RF-10)
            GameEvents.RaisePointsChanged(D.puntos);

            var isla = Cfg.GetIsland(reto.isla);
            if (isla != null && IsIslandComplete(isla))
                GameEvents.RaiseIslandCompleted(isla);

            RefreshUnlocks(true);
            GameEvents.RaiseProgressChanged(ProgressPercent);
        }

        public void RegisterMistake(string islaId)
        {
            if (!string.IsNullOrEmpty(islaId) && !D.islasConErrores.Contains(islaId))
                D.islasConErrores.Add(islaId);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || D.puntos < amount) return false;
            D.puntos -= amount;
            GameEvents.RaisePointsChanged(D.puntos);
            return true;
        }

        /// <summary>Se llama al entrar en una isla. Guardar al cambiar de isla es uno de los puntos de guardado.</summary>
        public void EnterIsland(string islaId)
        {
            if (string.IsNullOrEmpty(islaId) || D.islaActual == islaId) return;

            D.islaActual = islaId;
            bool primeraVez = !D.islasVisitadas.Contains(islaId);
            if (primeraVez) D.islasVisitadas.Add(islaId);

            var isla = Cfg.GetIsland(islaId);
            if (isla != null) GameEvents.RaiseIslandEntered(isla, primeraVez);
            SaveProgress();
        }

        /// <summary>Guarda el progreso. Solo se llama después de acciones terminadas.</summary>
        public void SaveProgress()
        {
            if (player != null && player.enabled && player.gameObject.activeInHierarchy)
            {
                D.tienePosicion = true;
                D.posX = player.transform.position.x;
                D.posY = player.transform.position.y;
                // La posición del bote solo se registra cuando el personaje está en tierra,
                // para que al continuar el bote quede donde el personaje lo dejó.
                if (boat != null)
                {
                    D.tieneBote = true;
                    D.boteX = boat.position.x;
                    D.boteY = boat.position.y;
                }
            }
            SaveManager.Instance.Save();
        }

        private void RefreshUnlocks(bool notify)
        {
            foreach (var isla in Cfg.IslasOrdenadas)
            {
                if (!IsIslandUnlocked(isla.id) || D.islasHabilitadas.Contains(isla.id)) continue;
                D.islasHabilitadas.Add(isla.id);
                if (notify) GameEvents.RaiseIslandUnlocked(isla);
            }
        }
    }
}

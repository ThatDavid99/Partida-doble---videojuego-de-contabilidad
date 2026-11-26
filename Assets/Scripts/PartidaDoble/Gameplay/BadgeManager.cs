using System.Linq;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Sistema de insignias (Tabla 11). Reacciona a los eventos del juego sin que quienes
    /// los emiten lo conozcan (Observer).
    /// </summary>
    public class BadgeManager : MonoBehaviour
    {
        public const string PrimerPaso = "primer_paso";
        public const string SinErrores = "sin_errores";
        public const string Coleccionista = "coleccionista";
        public const string RecorridoCompleto = "recorrido_completo";

        public static BadgeManager Instance { get; private set; }

        private SaveData D => SaveManager.Instance.Data;
        private PartidaDobleConfig Cfg => PartidaDobleConfig.Instance;

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            GameEvents.ChallengeSolved += OnChallengeSolved;
            GameEvents.IslandCompleted += OnIslandCompleted;
            GameEvents.EmotePurchased += OnEmotePurchased;
            GameEvents.ProgressChanged += OnProgressChanged;
        }

        private void OnDisable()
        {
            GameEvents.ChallengeSolved -= OnChallengeSolved;
            GameEvents.IslandCompleted -= OnIslandCompleted;
            GameEvents.EmotePurchased -= OnEmotePurchased;
            GameEvents.ProgressChanged -= OnProgressChanged;
        }

        public bool Has(string id) => D.insignias.Contains(id);

        public void Award(string id)
        {
            if (string.IsNullOrEmpty(id) || Has(id)) return;
            D.insignias.Add(id);
            var def = Cfg.GetBadge(id) ?? new BadgeDefinition { id = id, nombre = id };
            GameEvents.RaiseBadgeUnlocked(def);
        }

        private void OnChallengeSolved(ChallengeData reto, bool sinErrores) => Award(PrimerPaso);

        private void OnIslandCompleted(IslandConfig isla)
        {
            Award(isla.insigniaId);
            if (ProgressManager.Instance != null && !ProgressManager.Instance.IslandHadMistakes(isla.id))
                Award(SinErrores);
        }

        private void OnEmotePurchased(EmoteItem e)
        {
            if (Cfg.emoticonos.Count > 0 && Cfg.emoticonos.All(x => D.emoticonos.Contains(x.id)))
                Award(Coleccionista);
        }

        private void OnProgressChanged(float porcentaje)
        {
            if (porcentaje >= 99.99f) Award(RecorridoCompleto);
        }
    }
}

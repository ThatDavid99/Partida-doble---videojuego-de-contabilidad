using System;

namespace PartidaDoble
{
    /// <summary>
    /// Patrón Observer: canal de eventos del juego. Quien emite un evento no conoce
    /// a quienes reaccionan a él (contador de puntos, avance, insignias, interfaz).
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Reto resuelto correctamente. El bool indica si se resolvió sin errores.</summary>
        public static event Action<ChallengeData, bool> ChallengeSolved;
        public static event Action<int> PointsChanged;
        public static event Action<float> ProgressChanged;
        public static event Action<IslandConfig> IslandCompleted;
        public static event Action<IslandConfig> IslandUnlocked;
        public static event Action<IslandConfig, bool> IslandEntered;
        public static event Action<BadgeDefinition> BadgeUnlocked;
        public static event Action<EmoteItem> EmotePurchased;
        public static event Action<EmoteItem> EmoteEquipped;
        public static event Action GameSaved;
        public static event Action<string> Notification;

        public static void RaiseChallengeSolved(ChallengeData c, bool sinErrores) => ChallengeSolved?.Invoke(c, sinErrores);
        public static void RaisePointsChanged(int puntos) => PointsChanged?.Invoke(puntos);
        public static void RaiseProgressChanged(float porcentaje) => ProgressChanged?.Invoke(porcentaje);
        public static void RaiseIslandCompleted(IslandConfig isla) => IslandCompleted?.Invoke(isla);
        public static void RaiseIslandUnlocked(IslandConfig isla) => IslandUnlocked?.Invoke(isla);
        public static void RaiseIslandEntered(IslandConfig isla, bool primeraVez) => IslandEntered?.Invoke(isla, primeraVez);
        public static void RaiseBadgeUnlocked(BadgeDefinition b) => BadgeUnlocked?.Invoke(b);
        public static void RaiseEmotePurchased(EmoteItem e) => EmotePurchased?.Invoke(e);
        public static void RaiseEmoteEquipped(EmoteItem e) => EmoteEquipped?.Invoke(e);
        public static void RaiseGameSaved() => GameSaved?.Invoke();
        public static void Notify(string mensaje) => Notification?.Invoke(mensaje);
    }

    /// <summary>Indica a la escena del juego si debe iniciar una partida nueva o continuar.</summary>
    public static class GameSession
    {
        public enum StartMode { Auto, NewGame, Continue }
        public static StartMode Mode = StartMode.Auto;
    }
}

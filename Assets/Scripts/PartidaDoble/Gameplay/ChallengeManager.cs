using System;
using System.Linq;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Gestor de retos: presenta la situación y las cuatro opciones en orden aleatorio,
    /// evalúa la respuesta, muestra la retroalimentación y exige repetir el reto si la
    /// respuesta es incorrecta, con las opciones en un orden distinto (RF-06 a RF-10).
    /// Si el reto tiene una dinámica (persecución, búsqueda, lluvia o clasificación), las
    /// opciones se eligen jugando esa dinámica en lugar de pulsar un botón.
    /// </summary>
    public class ChallengeManager : MonoBehaviour
    {
        public static ChallengeManager Instance { get; private set; }

        [SerializeField] private ChallengeView view;
        [SerializeField] private DynamicHUDView dynamicHud;
        [SerializeField] private ChallengeDynamic[] dynamics = new ChallengeDynamic[0];

        private ChallengeData current;
        private Transform giver;
        private ChallengeDynamic dynamic;
        private int[] order;
        private float timeLeft;
        private bool timing;
        private bool answered;
        private bool hadMistake;
        private bool briefed;
        private Action onFinished;

        public bool IsRunning => current != null;

        private void Awake() => Instance = this;

        private void Start()
        {
            if (dynamicHud != null) dynamicHud.Hide();
        }

        public void StartChallenge(ChallengeData reto, Transform giver = null, Action onFinished = null)
        {
            if (reto == null || IsRunning) return;
            current = reto;
            this.giver = giver;
            this.onFinished = onFinished;
            hadMistake = false;
            briefed = false;
            order = null;
            dynamic = dynamics.FirstOrDefault(d => d != null && d.Id == reto.Dinamica);
            if (reto.Dinamica != "seleccion" && dynamic == null)
                Debug.LogWarning($"[Partida Doble] El reto '{reto.id}' usa la dinámica '{reto.dinamica}', que no existe. Se usará selección directa.");
            Present();
        }

        private void Present()
        {
            int n = current.opciones?.Length ?? 0;
            order = ShuffledOrder(n, order, current.IndiceCorrecto);
            var shown = new string[n];
            for (int i = 0; i < n; i++) shown[i] = current.opciones[order[i]];

            answered = false;
            timing = false;
            timeLeft = current.tiempoLimite;

            var cfg = PartidaDobleConfig.Instance;
            var isla = cfg.GetIsland(current.isla);
            string islandName = isla != null ? isla.nombre : "";
            var portrait = cfg.GetPortrait(current.personaje);

            GameManager.Instance.EnterChallenge();

            if (dynamic == null)
            {
                // Selección directa: botones con las cuatro opciones.
                view.ShowChallenge(current, shown, portrait, islandName, OnOptionSelected);
                StartTimer();
                return;
            }

            if (!briefed)
            {
                // Primer intento: se presenta la situación, la pregunta y las instrucciones.
                briefed = true;
                view.ShowBriefing(current, portrait, islandName, dynamic.Instructions(current), () => BeginDynamic(shown));
                view.SetTimer(current.TieneTiempoLimite, timeLeft);
            }
            else
            {
                BeginDynamic(shown);
            }
        }

        private void BeginDynamic(string[] shown)
        {
            view.Hide();
            if (dynamic.UsesWorld)
            {
                if (dynamicHud != null) dynamicHud.ShowFor(current, dynamic.Hint(current));
                GameManager.Instance.EnterDynamic();
            }
            else
            {
                GameManager.Instance.EnterChallenge();
            }

            dynamic.Begin(new ChallengeContext
            {
                reto = current,
                options = shown,
                giver = giver,
                onPick = OnDynamicPick
            });
            StartTimer();
        }

        private void StartTimer()
        {
            timing = current.TieneTiempoLimite;
            UpdateTimerDisplays();
        }

        private void UpdateTimerDisplays()
        {
            bool visible = current != null && current.TieneTiempoLimite;
            float t = Mathf.Max(0f, timeLeft);
            view.SetTimer(visible, t);
            if (dynamicHud != null) dynamicHud.SetTimer(visible, t);
            if (dynamic != null) dynamic.SetTimer(visible, t);
        }

        private void Update()
        {
            if (!timing || answered) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            if (dynamic != null && dynamic.IsRunning && dynamic.HoldsTimer) return; // presentación animada

            timeLeft -= Time.deltaTime;
            UpdateTimerDisplays();
            if (timeLeft <= 0f)
            {
                StopDynamic();
                Resolve(-1, true);
            }
        }

        private void OnOptionSelected(int shownIndex)
        {
            if (answered || current == null || GameManager.Instance.IsPaused) return;
            Resolve(shownIndex, false);
        }

        private void OnDynamicPick(int shownIndex)
        {
            if (answered || current == null) return;
            if (dynamicHud != null) dynamicHud.Hide();
            Resolve(shownIndex, false);
        }

        private void StopDynamic()
        {
            if (dynamic != null && dynamic.IsRunning) dynamic.End();
            if (dynamicHud != null) dynamicHud.Hide();
        }

        private void Resolve(int shownIndex, bool timeout)
        {
            answered = true;
            timing = false;

            int correctShown = Array.IndexOf(order, current.IndiceCorrecto);
            bool correct = !timeout && shownIndex >= 0 && order[shownIndex] == current.IndiceCorrecto;
            string correctText = dynamic == null
                ? $"{(char)('A' + correctShown)}. {current.opciones[current.IndiceCorrecto]}"
                : current.opciones[current.IndiceCorrecto];

            GameManager.Instance.EnterFeedback();
            if (dynamic != null) view.ShowResultBackdrop(current);
            else view.MarkAnswer(shownIndex, correctShown, correct);

            if (correct)
            {
                // Evento observado por el contador de puntos, el avance y las insignias.
                GameEvents.RaiseChallengeSolved(current, !hadMistake);
                ProgressManager.Instance.SaveProgress(); // punto de guardado: reto completado
                AudioManager.Instance.Play(Sfx.Correct);

                string body = $"+{ContentRepository.PointsPerChallenge} puntos";
                if (!string.IsNullOrWhiteSpace(current.retroalimentacion)) body += "\n" + current.retroalimentacion;
                view.ShowFeedback(true, "¡Respuesta correcta!", body, "Continuar", Finish);
            }
            else
            {
                hadMistake = true;
                ProgressManager.Instance.RegisterMistake(current.isla);
                AudioManager.Instance.Play(Sfx.Incorrect);

                string title = timeout ? "¡Se acabó el tiempo!" : "Respuesta incorrecta";
                string body = $"La respuesta correcta era:\n{correctText}";
                if (!string.IsNullOrWhiteSpace(current.retroalimentacion)) body += "\n" + current.retroalimentacion;
                body += dynamic == null
                    ? "\nDebes repetir el reto: las opciones cambiarán de orden."
                    : "\nDebes repetir el reto: las respuestas cambiarán de lugar.";
                view.ShowFeedback(false, title, body, "Intentar de nuevo", Present);
            }
        }

        private void Finish()
        {
            view.Hide();
            current = null;
            dynamic = null;
            var callback = onFinished;
            onFinished = null;
            GameManager.Instance.ReturnToExploration();
            callback?.Invoke();
        }

        /// <summary>Abandona el reto sin completarlo (desde la pausa). Podrá retomarse después.</summary>
        public void Abort()
        {
            if (!IsRunning) return;
            StopDynamic();
            view.Hide();
            current = null;
            dynamic = null;
            onFinished = null;
            timing = false;
            GameManager.Instance.ReturnToExploration();
        }

        /// <summary>
        /// Permutación aleatoria distinta de la anterior en la que, además, la respuesta correcta
        /// cambia de posición (RF-09): el reto no puede resolverse eligiendo la misma posición.
        /// </summary>
        private static int[] ShuffledOrder(int n, int[] previous, int correct)
        {
            var result = new int[n];
            bool hasPrevious = previous != null && previous.Length == n;
            int previousCorrectPos = hasPrevious ? Array.IndexOf(previous, correct) : -1;
            for (int attempt = 0; attempt < 50; attempt++)
            {
                for (int i = 0; i < n; i++) result[i] = i;
                for (int i = n - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (result[i], result[j]) = (result[j], result[i]);
                }
                if (!hasPrevious) break;
                bool moved = n < 2 || previousCorrectPos < 0 || Array.IndexOf(result, correct) != previousCorrectPos;
                if (moved && !SameOrder(result, previous)) return result;
            }
            if (hasPrevious && n >= 2 && previousCorrectPos >= 0 && Array.IndexOf(result, correct) == previousCorrectPos)
            {
                // Respaldo determinista: intercambia la correcta con la posición siguiente.
                int other = (previousCorrectPos + 1) % n;
                (result[previousCorrectPos], result[other]) = (result[other], result[previousCorrectPos]);
            }
            return result;
        }

        private static bool SameOrder(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}

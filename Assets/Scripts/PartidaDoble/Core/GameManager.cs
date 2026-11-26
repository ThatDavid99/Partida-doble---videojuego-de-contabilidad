using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PartidaDoble
{
    /// <summary>
    /// Gestor de juego (Singleton de escena): coordina el estado general de la partida
    /// mediante una máquina de estados.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Paneles")]
        [SerializeField] private UIPanel shopPanel;
        [SerializeField] private UIPanel badgesPanel;
        [SerializeField] private TutorialView tutorialView;
        [SerializeField] private PauseView pauseView;

        public GameState Current { get; private set; }
        public GameState PausedFrom { get; private set; }
        public bool IsNewGame { get; private set; }

        public bool IsPaused => Current is PauseState;
        public bool CanPlayerMove => Current != null && Current.AllowsMovement;
        public bool CanInteract => Current != null && Current.AllowsInteraction && StateSettled;
        /// <summary>True si el estado actual no cambió en este fotograma ni en el anterior (evita que una tecla actúe dos veces).</summary>
        public bool StateSettled => Time.frameCount > lastStateChangeFrame + 1;

        private ExplorationState exploration;
        private DialogueState dialogue;
        private ChallengeState challenge;
        private DynamicState dynamic;
        private FeedbackState feedback;
        private PauseState pause;
        private PanelState shopState;
        private PanelState badgesState;
        private PanelState tutorialState;

        private int lastStateChangeFrame;
        private readonly Queue<Action> pendingActions = new Queue<Action>();

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;

            exploration = new ExplorationState(this);
            dialogue = new DialogueState(this);
            challenge = new ChallengeState(this);
            dynamic = new DynamicState(this);
            feedback = new FeedbackState(this);
            pause = new PauseState(this, pauseView);
            shopState = new PanelState(this, shopPanel);
            badgesState = new PanelState(this, badgesPanel);
            tutorialState = new PanelState(this, tutorialView);

            // Carga de la partida antes de que los demás componentes consulten el progreso.
            var save = SaveManager.Instance;
            switch (GameSession.Mode)
            {
                case GameSession.StartMode.NewGame:
                    save.DeleteSave();
                    save.NewGame();
                    IsNewGame = true;
                    break;
                default:
                    IsNewGame = !save.Load();
                    break;
            }
            GameSession.Mode = GameSession.StartMode.Auto;
        }

        private void Start()
        {
            if (shopPanel) shopPanel.Hide();
            if (badgesPanel) badgesPanel.Hide();
            if (tutorialView) tutorialView.Hide();
            if (pauseView) pauseView.Hide();

            ChangeState(exploration);
            AudioManager.Instance.PlayMusic(true);

            if (ProgressManager.Instance != null)
                ProgressManager.Instance.Initialize(IsNewGame);

            if (IsNewGame) OpenTutorial();
        }

        private void Update()
        {
            Current?.Tick();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        // ---------- Transiciones ----------

        private void ChangeState(GameState next)
        {
            if (IsPaused) Resume();
            if (Current == next) return;
            Current?.Exit();
            Current = next;
            lastStateChangeFrame = Time.frameCount;
            Current.Enter();
        }

        public void ReturnToExploration() => ChangeState(exploration);
        public void EnterDialogue() => ChangeState(dialogue);
        public void EnterChallenge() => ChangeState(challenge);
        public void EnterDynamic() => ChangeState(dynamic);
        public void EnterFeedback() => ChangeState(feedback);

        public void OpenShop()
        {
            if (Current is ExplorationState) { AudioManager.Instance.Play(Sfx.Click); ChangeState(shopState); }
        }

        public void OpenBadges()
        {
            if (Current is ExplorationState) { AudioManager.Instance.Play(Sfx.Click); ChangeState(badgesState); }
        }

        public void OpenTutorial()
        {
            if (tutorialView == null) return;
            if (IsPaused)
            {
                // Desde la pausa el tutorial se abre como subpanel, sin salir de ella.
                tutorialView.Show();
                return;
            }
            if (Current is ExplorationState) ChangeState(tutorialState);
        }

        public void Pause()
        {
            if (IsPaused) return;
            PausedFrom = Current;
            Current = pause;
            lastStateChangeFrame = Time.frameCount;
            pause.Enter();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            pause.Exit();
            Current = PausedFrom ?? exploration;
            PausedFrom = null;
            lastStateChangeFrame = Time.frameCount;
        }

        /// <summary>Ejecuta una acción cuando el usuario vuelva a la exploración (p. ej. un diálogo de bienvenida).</summary>
        public void RunWhenExploring(Action action)
        {
            if (action != null) pendingActions.Enqueue(action);
        }

        public void RunPendingActions()
        {
            if (pendingActions.Count == 0 || Time.frameCount <= lastStateChangeFrame + 1) return;
            pendingActions.Dequeue()?.Invoke();
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(PartidaDobleConfig.Instance.escenaMenu);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

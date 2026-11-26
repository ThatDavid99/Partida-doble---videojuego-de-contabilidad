using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Menú principal: nueva partida, continuar, tutorial, configuración y salir (RF-01).</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private ConfirmView confirm;
        [SerializeField] private SettingsView settings;
        [SerializeField] private TutorialView tutorial;

        private void Start()
        {
            Time.timeScale = 1f;
            if (confirm) confirm.Hide();
            if (settings) settings.Hide();
            if (tutorial) tutorial.Hide();

            continueButton.interactable = SaveManager.Instance.HasSave;

            newGameButton.onClick.AddListener(OnNewGame);
            continueButton.onClick.AddListener(() => { Click(); StartGame(GameSession.StartMode.Continue); });
            tutorialButton.onClick.AddListener(() => { Click(); tutorial.Show(); });
            settingsButton.onClick.AddListener(() => { Click(); settings.Show(); });
            quitButton.onClick.AddListener(() =>
            {
                Click();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            AudioManager.Instance.PlayMusic(false);
            (continueButton.interactable ? continueButton : newGameButton).Select();
        }

        private static void Click() => AudioManager.Instance.Play(Sfx.Click);

        private void OnNewGame()
        {
            Click();
            if (SaveManager.Instance.HasSave)
            {
                confirm.Ask("Ya tienes una partida guardada. Si inicias una nueva, se perderá todo tu progreso: islas, retos, puntos, emoticonos e insignias. ¿Deseas continuar?",
                    "Nueva partida", () => StartGame(GameSession.StartMode.NewGame));
            }
            else
            {
                StartGame(GameSession.StartMode.NewGame);
            }
        }

        private void StartGame(GameSession.StartMode mode)
        {
            GameSession.Mode = mode;
            SceneManager.LoadScene(PartidaDobleConfig.Instance.escenaJuego);
        }
    }
}

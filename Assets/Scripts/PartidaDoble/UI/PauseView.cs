using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>Menú de pausa (RF-14), con acceso al tutorial y a la configuración de audio.</summary>
    public class PauseView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button abandonButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsView settings;
        [SerializeField] private TutorialView tutorial;
        [SerializeField] private ConfirmView confirm;

        public bool HasSubPanelOpen =>
            (settings != null && settings.IsOpen) || (tutorial != null && tutorial.IsOpen) || (confirm != null && confirm.IsOpen);

        private void Awake()
        {
            resumeButton.onClick.AddListener(() => { Click(); GameManager.Instance.Resume(); });
            tutorialButton.onClick.AddListener(() => { Click(); GameManager.Instance.OpenTutorial(); });
            settingsButton.onClick.AddListener(() => { Click(); settings.Show(); });
            abandonButton.onClick.AddListener(() =>
            {
                Click();
                confirm.Ask("¿Salir de este reto? Podrás volver a intentarlo cuando hables de nuevo con el habitante.",
                    "Salir del reto", () => ChallengeManager.Instance.Abort());
            });
            menuButton.onClick.AddListener(() =>
            {
                Click();
                confirm.Ask("¿Volver al menú principal? Se conserva lo guardado en el último punto de guardado (reto completado, cambio de isla o compra).",
                    "Ir al menú", () => GameManager.Instance.GoToMainMenu());
            });
            quitButton.onClick.AddListener(() =>
            {
                Click();
                confirm.Ask("¿Salir del juego? Se conserva lo guardado en el último punto de guardado.",
                    "Salir", () => GameManager.Instance.QuitGame());
            });
        }

        private static void Click() => AudioManager.Instance.Play(Sfx.Click);

        public void Show(bool inChallenge)
        {
            root.SetActive(true);
            abandonButton.gameObject.SetActive(inChallenge);
            resumeButton.Select();
        }

        public void Hide()
        {
            if (settings != null) settings.Hide();
            if (confirm != null) confirm.Hide();
            if (tutorial != null && GameManager.Instance != null && !(GameManager.Instance.Current is PanelState)) tutorial.Hide();
            root.SetActive(false);
        }
    }
}

using System.Collections;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PartidaDoble
{
    /// <summary>
    /// Interfaz durante el recorrido: porcentaje de avance, puntos (RF-11), indicador de
    /// guardado, misiones de la isla actual y accesos a la tienda, las insignias y la pausa.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private TextMeshProUGUI pointsText;
        [SerializeField] private Image avatar;
        [SerializeField] private Sprite defaultAvatar;
        [SerializeField] private CanvasGroup saveIndicator;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button badgesButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button missionsButton;
        [SerializeField] private GameObject missionsPanel;
        [SerializeField] private TextMeshProUGUI missionsText;

        private Coroutine saveRoutine;

        private void Awake()
        {
            shopButton.onClick.AddListener(() => GameManager.Instance.OpenShop());
            badgesButton.onClick.AddListener(() => GameManager.Instance.OpenBadges());
            pauseButton.onClick.AddListener(() => { AudioManager.Instance.Play(Sfx.Click); GameManager.Instance.Pause(); });
            missionsButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play(Sfx.Click);
                missionsPanel.SetActive(!missionsPanel.activeSelf);
                RefreshMissions();
            });
            if (saveIndicator != null) saveIndicator.alpha = 0f;
            if (missionsPanel != null) missionsPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.PointsChanged += OnPoints;
            GameEvents.ProgressChanged += OnProgress;
            GameEvents.GameSaved += OnSaved;
            GameEvents.EmoteEquipped += OnEmote;
            GameEvents.IslandEntered += OnIslandEntered;
            GameEvents.ChallengeSolved += OnSolved;
            GameEvents.IslandCompleted += OnIslandCompleted;
            GameEvents.IslandUnlocked += OnIslandCompleted;
        }

        private void OnDisable()
        {
            GameEvents.PointsChanged -= OnPoints;
            GameEvents.ProgressChanged -= OnProgress;
            GameEvents.GameSaved -= OnSaved;
            GameEvents.EmoteEquipped -= OnEmote;
            GameEvents.IslandEntered -= OnIslandEntered;
            GameEvents.ChallengeSolved -= OnSolved;
            GameEvents.IslandCompleted -= OnIslandCompleted;
            GameEvents.IslandUnlocked -= OnIslandCompleted;
        }

        private void Start()
        {
            if (ProgressManager.Instance != null)
            {
                OnPoints(ProgressManager.Instance.Points);
                OnProgress(ProgressManager.Instance.ProgressPercent);
            }
            OnEmote(ShopManager.Instance != null ? ShopManager.Instance.Equipped : null);
            RefreshMissions();
        }

        private void OnPoints(int p) => pointsText.text = p.ToString();
        private void OnProgress(float pct)
        {
            progressText.text = $"PROGRESO: {Mathf.FloorToInt(pct + 0.001f)}%";
            // El avance se publica después de registrar el reto como completado.
            RefreshMissions();
        }

        private void OnEmote(EmoteItem e)
        {
            if (avatar == null) return;
            avatar.sprite = e != null && e.icono != null ? e.icono : defaultAvatar;
        }

        private void OnIslandEntered(IslandConfig isla, bool first) => RefreshMissions();
        private void OnIslandCompleted(IslandConfig isla) => RefreshMissions();

        // Este aviso puede llegar antes de que el avance registre el reto; se actualiza también al final del cuadro.
        private void OnSolved(ChallengeData c, bool clean)
        {
            RefreshMissions();
            if (isActiveAndEnabled) StartCoroutine(RefreshNextFrame());
        }

        private IEnumerator RefreshNextFrame()
        {
            yield return null;
            RefreshMissions();
        }

        private void RefreshMissions()
        {
            if (missionsText == null || ProgressManager.Instance == null) return;
            var pm = ProgressManager.Instance;
            var isla = pm.CurrentIsland;
            var sb = new StringBuilder();

            if (isla == null || isla.EsIslaBase)
            {
                var next = PartidaDobleConfig.Instance.IslasOrdenadas.FirstOrDefault(i => !i.EsIslaBase && !pm.IsIslandComplete(i));
                sb.AppendLine(isla != null ? isla.nombre : "Archipiélago");
                sb.AppendLine(next != null ? $"Siguiente destino: {next.nombre}" : "¡Completaste todas las islas!");
                sb.AppendLine("Usa el bote (E en el muelle) para navegar.");
            }
            else
            {
                bool complete = pm.IsIslandComplete(isla);
                sb.AppendLine(complete ? $"{isla.nombre} (¡completada!)" : isla.nombre);
                int i = 1;
                foreach (var id in isla.retos)
                {
                    var r = ContentRepository.GetChallenge(id);
                    string who = r != null && !string.IsNullOrEmpty(r.personaje) ? r.personaje : $"Reto {i}";
                    sb.AppendLine($"{(pm.IsChallengeCompleted(id) ? "[X]" : "[  ]")} {who}");
                    i++;
                }
                if (complete)
                {
                    var next = PartidaDobleConfig.Instance.IslasOrdenadas.FirstOrDefault(x => !x.EsIslaBase && !pm.IsIslandComplete(x));
                    sb.AppendLine(next != null ? $"Siguiente destino: {next.nombre} (usa el bote)" : "¡Completaste todas las islas!");
                }
            }
            missionsText.text = sb.ToString().TrimEnd();
        }

        private void OnSaved()
        {
            if (saveIndicator == null) return;
            if (saveRoutine != null) StopCoroutine(saveRoutine);
            saveRoutine = StartCoroutine(SaveRoutine());
        }

        private IEnumerator SaveRoutine()
        {
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { saveIndicator.alpha = t / 0.25f; yield return null; }
            saveIndicator.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.5f);
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { saveIndicator.alpha = 1f - t / 0.5f; yield return null; }
            saveIndicator.alpha = 0f;
            saveRoutine = null;
        }
    }
}

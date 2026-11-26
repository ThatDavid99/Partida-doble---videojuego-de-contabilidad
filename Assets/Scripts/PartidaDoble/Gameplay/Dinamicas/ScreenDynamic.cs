using TMPro;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Base de los minijuegos que se juegan en pantalla (puntería, topos, ruleta, vasos,
    /// memoria, laberinto). Muestra la situación, la pregunta y el temporizador del reto.
    /// </summary>
    public abstract class ScreenDynamic : ChallengeDynamic
    {
        [SerializeField] protected GameObject root;
        [SerializeField] protected TextMeshProUGUI situationText;
        [SerializeField] protected TextMeshProUGUI questionText;
        [SerializeField] protected GameObject timerRoot;
        [SerializeField] protected TextMeshProUGUI timerText;
        [SerializeField] protected TextMeshProUGUI statusText;

        /// <summary>True mientras se puede jugar (no en pausa).</summary>
        protected bool Active
        {
            get
            {
                var gm = GameManager.Instance;
                return IsRunning && gm != null && !gm.IsPaused;
            }
        }

        protected virtual void Awake()
        {
            if (root != null) root.SetActive(false);
        }

        protected override void OnBegin()
        {
            root.SetActive(true);
            if (situationText != null) situationText.text = Ctx.reto.situacion;
            if (questionText != null) questionText.text = Ctx.reto.pregunta;
            SetStatus("");
            Setup();
        }

        protected override void OnEnd()
        {
            StopAllCoroutines();
            Cleanup();
            root.SetActive(false);
        }

        /// <summary>Prepara el minijuego con las opciones de Ctx.</summary>
        protected abstract void Setup();

        /// <summary>Limpia lo creado en Setup.</summary>
        protected virtual void Cleanup() { }

        public override void SetTimer(bool visible, float seconds)
        {
            if (timerRoot != null) timerRoot.SetActive(visible);
            if (!visible || timerText == null) return;
            int s = Mathf.CeilToInt(seconds);
            timerText.text = $"Tiempo: {s / 60:00}:{s % 60:00}";
        }

        protected void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }

        /// <summary>Elige la opción indicada (en el orden mostrado).</summary>
        protected void Choose(int shownIndex)
        {
            if (!Active) return;
            AudioManager.Instance.Play(Sfx.Click);
            Pick(shownIndex);
        }

        /// <summary>Colores que identifican las cuatro opciones en los minijuegos.</summary>
        public static readonly Color[] OptionColors =
        {
            new Color(0.55f, 0.75f, 1f), new Color(1f, 0.62f, 0.68f), new Color(1f, 0.88f, 0.42f), new Color(0.6f, 0.92f, 0.6f)
        };

        public static readonly string[] OptionColorNames = { "azul", "rosada", "amarilla", "verde" };
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>Habitante que propone uno o varios retos.</summary>
    public class ChallengeGiver : Interactable
    {
        [Tooltip("Nombre del personaje (debe coincidir con la lista de personajes de la configuración).")]
        public string personaje = "Habitante";
        [Tooltip("Identificadores de los retos que propone este habitante, en orden.")]
        public string[] retos = new string[0];
        [Tooltip("Archivo de diálogo (sin extensión) que se muestra antes de proponer el reto.")]
        public string dialogoIntro;
        [Tooltip("Archivo de diálogo (sin extensión) cuando ya se resolvieron todos sus retos.")]
        public string dialogoCompletado;

        [SerializeField] private GameObject pendingMarker;

        private void Start() => RefreshMarker();
        private void OnEnable() => GameEvents.ChallengeSolved += OnSolved;
        private void OnDisable() => GameEvents.ChallengeSolved -= OnSolved;
        private void OnSolved(ChallengeData c, bool clean) => RefreshMarker();

        private ChallengeData NextPending()
        {
            var pm = ProgressManager.Instance;
            return retos.Select(ContentRepository.GetChallenge)
                        .FirstOrDefault(c => c != null && (pm == null || !pm.IsChallengeCompleted(c.id)));
        }

        private bool hasPending;

        private void RefreshMarker()
        {
            hasPending = NextPending() != null;
            ApplyMarker();
        }

        protected override void Update()
        {
            base.Update();
            ApplyMarker();
        }

        /// <summary>
        /// El ícono de reto pendiente se oculta mientras el personaje está en rango,
        /// para que solo se vea el indicador de interacción (E).
        /// </summary>
        private void ApplyMarker()
        {
            if (pendingMarker == null) return;
            bool show = hasPending && !InRange;
            if (pendingMarker.activeSelf != show) pendingMarker.SetActive(show);
        }

        protected override void Interact()
        {
            var dm = DialogueManager.Instance;
            var reto = NextPending();

            if (reto == null)
            {
                var done = ForSpeaker(ContentRepository.LoadDialogue(dialogoCompletado), personaje);
                if (done.Count == 0) done.Add(Line(personaje, "¡Gracias por tu ayuda, ContaBunny! Aquí ya todo está en orden."));
                dm.Play(done);
                return;
            }

            if (!ProgressManager.Instance.IsIslandUnlocked(reto.isla))
            {
                dm.Play(new List<DialogueLine> { Line(personaje, "Todavía no puedo pedirte ayuda. Primero completa los retos de la isla anterior.") });
                return;
            }

            string pregunta = string.IsNullOrEmpty(reto.zona) ? "¿Deseas aceptar el reto?" : $"{reto.zona}. ¿Deseas aceptar el reto?";
            if (reto.TieneTiempoLimite) pregunta += $" (Tiempo límite: {Mathf.RoundToInt(reto.tiempoLimite)} s)";

            dm.Play(ForSpeaker(ContentRepository.LoadDialogue(dialogoIntro), personaje), onComplete: () =>
                dm.Ask(Line(personaje, pregunta), "Aceptar", "Rechazar",
                    () => ChallengeManager.Instance.StartChallenge(reto, transform),
                    null));
        }
    }
}

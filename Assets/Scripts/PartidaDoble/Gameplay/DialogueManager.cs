using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>
    /// Sistema de diálogos. Las líneas se leen de archivos .txt (ContentRepository).
    /// El usuario puede cerrar el diálogo en cualquier momento (botón X o Esc).
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [SerializeField] private DialogueView view;

        private readonly Queue<DialogueLine> queue = new Queue<DialogueLine>();
        private Action onComplete;
        private Action onCancel;
        private bool choiceActive;
        private float inputCooldown;

        public bool IsRunning { get; private set; }

        private void Awake() => Instance = this;

        private void Start()
        {
            if (view != null)
            {
                view.Hide();
                view.Bind(Advance, Cancel);
            }
        }

        public void PlayFile(string file, Action onComplete = null, Action onCancel = null) =>
            Play(ContentRepository.LoadDialogue(file), onComplete, onCancel);

        public void Play(IList<DialogueLine> lines, Action onComplete = null, Action onCancel = null)
        {
            if (IsRunning) return;
            if (lines == null || lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            queue.Clear();
            foreach (var l in lines) queue.Enqueue(l);
            this.onComplete = onComplete;
            this.onCancel = onCancel;
            choiceActive = false;
            Begin();
            Next();
        }

        /// <summary>Muestra una pregunta con dos opciones (p. ej. «¿Deseas aceptar el reto?»).</summary>
        public void Ask(DialogueLine line, string accept, string reject, Action onAccept, Action onReject)
        {
            if (IsRunning) return;
            queue.Clear();
            onComplete = null;
            onCancel = onReject;
            choiceActive = true;
            Begin();
            view.ShowChoice(line.personaje, PartidaDobleConfig.Instance.GetPortrait(line.personaje), line.texto,
                accept, reject,
                () => { End(); onAccept?.Invoke(); },
                () => { End(); onReject?.Invoke(); });
        }

        private void Begin()
        {
            IsRunning = true;
            inputCooldown = 0.2f;
            GameManager.Instance.EnterDialogue();
            view.Show();
        }

        private void Update()
        {
            if (!IsRunning || GameManager.Instance == null || GameManager.Instance.IsPaused) return;
            if (inputCooldown > 0f)
            {
                inputCooldown -= Time.unscaledDeltaTime;
                return;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                Cancel();
                return;
            }

            if (!choiceActive && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                Advance();
        }

        private void Advance()
        {
            if (!IsRunning || choiceActive) return;
            if (view.IsTyping)
            {
                view.CompleteTyping();
                return;
            }
            Next();
        }

        private void Next()
        {
            if (queue.Count == 0)
            {
                var callback = onComplete;
                End();
                callback?.Invoke();
                return;
            }

            var line = queue.Dequeue();
            view.SetLine(line.personaje, PartidaDobleConfig.Instance.GetPortrait(line.personaje), line.texto);
        }

        public void Cancel()
        {
            if (!IsRunning) return;
            var callback = onCancel;
            End();
            callback?.Invoke();
        }

        private void End()
        {
            IsRunning = false;
            choiceActive = false;
            queue.Clear();
            onComplete = null;
            onCancel = null;
            view.Hide();
            GameManager.Instance.ReturnToExploration();
        }
    }
}

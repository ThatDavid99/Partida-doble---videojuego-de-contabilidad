using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>Habitante o letrero que solo muestra un diálogo.</summary>
    public class StoryNPC : Interactable
    {
        public string personaje = "Habitante";
        [Tooltip("Archivo de diálogo (sin extensión).")]
        public string dialogo;
        [TextArea] public string textoAlternativo;

        protected override void Interact()
        {
            var lines = ForSpeaker(ContentRepository.LoadDialogue(dialogo), personaje);
            if (lines.Count == 0 && !string.IsNullOrWhiteSpace(textoAlternativo))
                lines.Add(Line(personaje, textoAlternativo));
            DialogueManager.Instance.Play(lines);
        }
    }
}

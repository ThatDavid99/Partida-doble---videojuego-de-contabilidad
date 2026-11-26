using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Clips de audio del juego. Vive en Assets/Resources/PartidaDobleAudio.asset.</summary>
    [CreateAssetMenu(fileName = "PartidaDobleAudio", menuName = "Partida Doble/Biblioteca de audio")]
    public class AudioLibrary : ScriptableObject
    {
        public AudioClip musicaMenu;
        public AudioClip musicaJuego;
        public AudioClip clic;
        public AudioClip correcto;
        public AudioClip incorrecto;
        public AudioClip islaHabilitada;
        public AudioClip insignia;
        public AudioClip compra;
        public AudioClip guardado;
    }
}

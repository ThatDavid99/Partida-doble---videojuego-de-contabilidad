using Unity.Cinemachine;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Estado de «cinemática» de las presentaciones de los retos: mientras está activa, los
    /// habitantes que caminan se quedan quietos y la cámara sigue un punto de interés (p. ej. el cofre)
    /// en lugar del personaje. Al terminar, la cámara vuelve a seguir al personaje.
    /// </summary>
    public static class Cinematic
    {
        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active = false;
            cam = null;
            previousFollow = null;
            focus = null;
        }

        private static CinemachineCamera cam;
        private static Transform previousFollow;
        private static Transform focus;

        /// <summary>Empieza la cinemática y enfoca la cámara en el punto indicado.</summary>
        public static void Begin(Vector2 point)
        {
            Active = true;
            if (cam == null) cam = Object.FindAnyObjectByType<CinemachineCamera>();
            if (cam == null) return;
            if (focus == null) focus = new GameObject("FocoCinematica").transform;
            focus.position = point;
            if (cam.Follow != focus)
            {
                previousFollow = cam.Follow;
                cam.Follow = focus;
            }
        }

        /// <summary>Mueve el punto que sigue la cámara durante la cinemática.</summary>
        public static void Focus(Vector2 point)
        {
            if (focus != null) focus.position = point;
        }

        /// <summary>Termina la cinemática: los habitantes siguen caminando y la cámara vuelve al personaje.</summary>
        public static void End()
        {
            Active = false;
            if (cam != null && focus != null && cam.Follow == focus)
                cam.Follow = previousFollow;
            previousFollow = null;
        }
    }
}

using System;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Datos que recibe una dinámica al comenzar.</summary>
    public class ChallengeContext
    {
        public ChallengeData reto;
        /// <summary>Opciones en el orden en que se muestran en este intento.</summary>
        public string[] options;
        /// <summary>Habitante que propuso el reto (centro de las dinámicas en el mundo).</summary>
        public Transform giver;
        /// <summary>Se llama con el índice (en el orden mostrado) de la opción elegida.</summary>
        public Action<int> onPick;
    }

    /// <summary>
    /// Dinámica de un reto: una forma entretenida de elegir una de las cuatro opciones
    /// (atrapar, buscar y entregar, atrapar al vuelo, clasificar). La pregunta, la
    /// retroalimentación, el reintento y los puntos los sigue gestionando el ChallengeManager.
    /// </summary>
    public abstract class ChallengeDynamic : MonoBehaviour
    {
        /// <summary>Valor del campo "dinamica" en retos.json.</summary>
        public abstract string Id { get; }

        /// <summary>Instrucciones que se muestran antes de comenzar.</summary>
        public abstract string Instructions(ChallengeData reto);

        /// <summary>Texto breve que se muestra mientras se juega.</summary>
        public virtual string Hint(ChallengeData reto) => "";

        /// <summary>True si se juega moviendo al personaje por el mapa; false si es un minijuego en pantalla.</summary>
        public virtual bool UsesWorld => false;

        /// <summary>True mientras se reproduce una presentación animada: el tiempo límite no corre.</summary>
        public virtual bool HoldsTimer => false;

        protected ChallengeContext Ctx { get; private set; }
        public bool IsRunning => Ctx != null;

        public void Begin(ChallengeContext ctx)
        {
            Ctx = ctx;
            OnBegin();
        }

        public void End()
        {
            if (Ctx == null) return;
            OnEnd();
            Ctx = null;
        }

        /// <summary>Muestra el tiempo restante (las dinámicas en pantalla tienen su propio indicador).</summary>
        public virtual void SetTimer(bool visible, float seconds) { }

        protected abstract void OnBegin();
        protected abstract void OnEnd();

        /// <summary>Termina la dinámica con la opción elegida.</summary>
        protected void Pick(int shownIndex)
        {
            var ctx = Ctx;
            if (ctx == null) return;
            End();
            ctx.onPick?.Invoke(shownIndex);
        }

        protected static string Letter(int i) => ((char)('A' + i)).ToString();
    }
}

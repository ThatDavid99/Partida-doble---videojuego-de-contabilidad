using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    public enum GameStateId { Exploration, Dialogue, Challenge, Dynamic, Feedback, Shop, Pause }

    /// <summary>
    /// Patrón State: cada situación del juego define su comportamiento y sus transiciones,
    /// sin estructuras condicionales compartidas.
    /// </summary>
    public abstract class GameState
    {
        protected readonly GameManager gm;
        protected GameState(GameManager gm) { this.gm = gm; }

        public abstract GameStateId Id { get; }
        public virtual bool AllowsMovement => false;
        public virtual bool AllowsInteraction => false;
        public virtual void Enter() { }
        public virtual void Exit() { }
        public virtual void Tick() { }

        protected static bool Pressed(Key key)
        {
            var kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }
    }

    /// <summary>El personaje recorre el mapa e interactúa con los habitantes.</summary>
    public class ExplorationState : GameState
    {
        public ExplorationState(GameManager gm) : base(gm) { }
        public override GameStateId Id => GameStateId.Exploration;
        public override bool AllowsMovement => true;
        public override bool AllowsInteraction => true;

        public override void Tick()
        {
            if (Pressed(Key.Escape) || Pressed(Key.P)) gm.Pause();
            else if (Pressed(Key.T)) gm.OpenShop();
            else if (Pressed(Key.I)) gm.OpenBadges();
            else gm.RunPendingActions();
        }
    }

    /// <summary>Se muestran las líneas de un habitante. El diálogo se puede cerrar en cualquier momento.</summary>
    public class DialogueState : GameState
    {
        public DialogueState(GameManager gm) : base(gm) { }
        public override GameStateId Id => GameStateId.Dialogue;

        public override void Tick()
        {
            if (Pressed(Key.P)) gm.Pause();
        }
    }

    /// <summary>Se muestra la situación y las cuatro opciones del reto.</summary>
    public class ChallengeState : GameState
    {
        public ChallengeState(GameManager gm) : base(gm) { }
        public override GameStateId Id => GameStateId.Challenge;

        public override void Tick()
        {
            if (Pressed(Key.Escape) || Pressed(Key.P)) gm.Pause();
        }
    }

    /// <summary>
    /// Dinámica de un reto en el mapa (persecución, búsqueda): el personaje se mueve, pero no puede
    /// hablar con otros habitantes ni usar el bote hasta terminar el reto.
    /// </summary>
    public class DynamicState : GameState
    {
        public DynamicState(GameManager gm) : base(gm) { }
        public override GameStateId Id => GameStateId.Dynamic;
        public override bool AllowsMovement => true;

        public override void Tick()
        {
            if (Pressed(Key.Escape) || Pressed(Key.P)) gm.Pause();
        }
    }

    /// <summary>Se muestra si la respuesta fue correcta y cuál era la respuesta correcta.</summary>
    public class FeedbackState : GameState
    {
        public FeedbackState(GameManager gm) : base(gm) { }
        public override GameStateId Id => GameStateId.Feedback;

        public override void Tick()
        {
            if (Pressed(Key.Escape) || Pressed(Key.P)) gm.Pause();
        }
    }

    /// <summary>Paneles de consulta: tienda, insignias y tutorial.</summary>
    public class PanelState : GameState
    {
        private readonly UIPanel panel;
        public PanelState(GameManager gm, UIPanel panel) : base(gm) { this.panel = panel; }
        public override GameStateId Id => GameStateId.Shop;

        public override void Enter()
        {
            if (panel != null) panel.Show();
        }

        public override void Exit()
        {
            if (panel != null) panel.Hide();
        }

        public override void Tick()
        {
            if (Pressed(Key.Escape)) gm.ReturnToExploration();
        }
    }

    /// <summary>Detiene el juego; se superpone al estado en que se encontraba el usuario.</summary>
    public class PauseState : GameState
    {
        private readonly PauseView view;
        public PauseState(GameManager gm, PauseView view) : base(gm) { this.view = view; }
        public override GameStateId Id => GameStateId.Pause;

        public override void Enter()
        {
            Time.timeScale = 0f;
            if (view != null) view.Show(gm.PausedFrom is ChallengeState || gm.PausedFrom is FeedbackState);
        }

        public override void Exit()
        {
            Time.timeScale = 1f;
            if (view != null) view.Hide();
        }

        public override void Tick()
        {
            if (view != null && view.HasSubPanelOpen) return;
            if (Pressed(Key.Escape) || Pressed(Key.P)) gm.Resume();
        }
    }
}

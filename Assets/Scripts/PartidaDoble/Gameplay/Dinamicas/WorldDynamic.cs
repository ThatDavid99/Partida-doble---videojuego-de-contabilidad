using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>
    /// Base de las dinámicas que se juegan moviendo al personaje por el mapa
    /// (persecución, búsqueda y entrega).
    /// </summary>
    public abstract class WorldDynamic : ChallengeDynamic
    {
        [SerializeField] protected DynamicPromptView prompt;
        [SerializeField] protected DynamicHUDView hud;
        [SerializeField] private GameObject indicatorPrefab;
        [SerializeField] private float indicatorHeight = 1.1f;

        protected Transform player;
        private GameObject indicator;

        public override bool UsesWorld => true;

        /// <summary>True mientras el usuario puede moverse e interactuar dentro de la dinámica.</summary>
        protected bool Playing
        {
            get
            {
                var gm = GameManager.Instance;
                return IsRunning && gm != null && gm.Current is DynamicState && gm.StateSettled;
            }
        }

        protected bool InteractPressed => Playing && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        protected override void OnBegin()
        {
            var pm = FindAnyObjectByType<PlayerMovement>();
            player = pm != null ? pm.transform : null;
            EnsureIndicator();
            Spawn();
        }

        protected override void OnEnd()
        {
            if (prompt != null) prompt.Hide();
            if (indicator != null) indicator.SetActive(false);
            Despawn();
        }

        protected abstract void Spawn();
        protected abstract void Despawn();

        protected Vector2 Center => Ctx != null && Ctx.giver != null ? (Vector2)Ctx.giver.position
                                  : player != null ? (Vector2)player.position : Vector2.zero;

        // ---------- Indicador de interacción (E) ----------

        private void EnsureIndicator()
        {
            if (indicator != null || indicatorPrefab == null) return;
            indicator = Instantiate(indicatorPrefab);
            indicator.name = "IndicadorDinamica";
            // El indicador se mueve con el objetivo: se quita el componente que lo deja fijo.
            foreach (var lev in indicator.GetComponentsInChildren<LevitatingObject>(true)) Destroy(lev);
            foreach (var sr in indicator.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "UI";
                sr.sortingOrder = 100;
            }
            indicator.SetActive(false);
        }

        protected void ShowIndicator(Transform target)
        {
            if (indicator == null) return;
            bool show = target != null && Playing;
            if (indicator.activeSelf != show) indicator.SetActive(show);
            if (show)
                indicator.transform.position = target.position + new Vector3(0, indicatorHeight + Mathf.Sin(Time.time * 4f) * 0.05f, 0);
        }

        // ---------- Avisos ----------

        protected void OpenPrompt(string title, string body, string accept, string reject, Action onAccept, Action onReject)
        {
            GameManager.Instance.EnterChallenge(); // el personaje se detiene mientras decide
            if (indicator != null) indicator.SetActive(false);
            prompt.Ask(title, body, accept, reject,
                () => onAccept?.Invoke(),
                () =>
                {
                    if (IsRunning) GameManager.Instance.EnterDynamic();
                    onReject?.Invoke();
                });
        }
    }
}

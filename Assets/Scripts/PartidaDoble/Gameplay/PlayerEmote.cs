using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PartidaDoble
{
    /// <summary>Muestra sobre el personaje el emoticono equipado al pulsar Q.</summary>
    public class PlayerEmote : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bubble;
        [SerializeField] private float duration = 2.5f;

        private Coroutine routine;

        private void Start()
        {
            if (bubble != null) bubble.gameObject.SetActive(false);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.qKey.wasPressedThisFrame) return;
            if (GameManager.Instance == null || !GameManager.Instance.CanPlayerMove) return;

            var emote = ShopManager.Instance != null ? ShopManager.Instance.Equipped : null;
            if (emote == null)
            {
                GameEvents.Notify("Aún no tienes emoticonos. Cómpralos en la tienda (T).");
                return;
            }
            Show(emote.icono);
        }

        public void Show(Sprite sprite)
        {
            if (bubble == null || sprite == null) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowRoutine(sprite));
        }

        private IEnumerator ShowRoutine(Sprite sprite)
        {
            bubble.sprite = sprite;
            bubble.gameObject.SetActive(true);
            yield return new WaitForSeconds(duration);
            bubble.gameObject.SetActive(false);
            routine = null;
        }
    }
}

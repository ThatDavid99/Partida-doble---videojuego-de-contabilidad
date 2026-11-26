using TMPro;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Ficha que cae en la lluvia de respuestas. Se reutiliza mediante un pool.</summary>
    public class RainToken : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;

        public int Index { get; private set; }
        public float Speed { get; private set; }

        /// <summary>Segundos desde que salió (para la animación de aparición).</summary>
        public float Age { get; set; }

        public void Setup(int index, string text, float speed)
        {
            Index = index;
            Speed = speed;
            Age = 0f;
            label.text = text;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PartidaDoble
{
    /// <summary>Recibe los clics sobre el tablero del laberinto y los entrega en coordenadas locales.</summary>
    public class MazeBoard : MonoBehaviour, IPointerClickHandler
    {
        public event Action<Vector2> Clicked;

        public void OnPointerClick(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local))
                Clicked?.Invoke(local);
        }
    }
}

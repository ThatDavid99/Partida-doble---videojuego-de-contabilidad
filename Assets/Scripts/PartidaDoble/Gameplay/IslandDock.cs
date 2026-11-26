using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Marca un muelle como destino de navegación. Indica a qué islas da acceso
    /// (por ejemplo, el muelle del mercado también lleva a la isla de costos por sus puentes).
    /// </summary>
    public class IslandDock : MonoBehaviour
    {
        [Tooltip("Identificadores de las islas a las que se llega desde este muelle.")]
        public string[] islas = new string[0];

        public bool Serves(string islaId) => System.Array.IndexOf(islas, islaId) >= 0;
    }
}

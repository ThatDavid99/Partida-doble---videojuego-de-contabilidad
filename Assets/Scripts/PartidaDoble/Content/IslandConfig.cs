using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Configuración de una isla (contenido separado del código).</summary>
    [CreateAssetMenu(fileName = "Isla", menuName = "Partida Doble/Configuración de isla")]
    public class IslandConfig : ScriptableObject
    {
        [Tooltip("Identificador usado en retos.json (campo 'isla').")]
        public string id;
        public string nombre;
        public string area;
        [Tooltip("Orden de habilitación: una isla se habilita cuando se completan todas las de menor orden.")]
        public int orden;
        [TextArea(2, 4)] public string proposito;

        [Tooltip("Identificadores de los retos de la isla, en retos.json.")]
        public string[] retos = new string[0];

        [Tooltip("Archivo de diálogo (sin extensión) que se muestra la primera vez que se llega a la isla.")]
        public string dialogoBienvenida;
        [Tooltip("Archivo de diálogo (sin extensión) que se muestra al completar la isla.")]
        public string dialogoCierre;
        [Tooltip("Insignia que se otorga al completar la isla.")]
        public string insigniaId;

        public bool EsIslaBase => retos == null || retos.Length == 0;
    }
}

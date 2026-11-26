using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Configuración general del juego. Vive en Assets/Resources/PartidaDobleConfig.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "PartidaDobleConfig", menuName = "Partida Doble/Configuración general")]
    public class PartidaDobleConfig : ScriptableObject
    {
        public List<IslandConfig> islas = new List<IslandConfig>();
        public List<EmoteItem> emoticonos = new List<EmoteItem>();
        public List<BadgeDefinition> insignias = new List<BadgeDefinition>();
        public List<CharacterProfile> personajes = new List<CharacterProfile>();
        public Sprite retratoPorDefecto;
        public string archivoRetos = "retos.json";
        public string archivoTutorial = "tutorial.txt";
        public string escenaJuego = "Main";
        public string escenaMenu = "MainMenu";

        private static PartidaDobleConfig instance;

        public static PartidaDobleConfig Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<PartidaDobleConfig>("PartidaDobleConfig");
                    if (instance == null)
                    {
                        Debug.LogError("[Partida Doble] No se encontró Resources/PartidaDobleConfig.asset");
                        instance = CreateInstance<PartidaDobleConfig>();
                    }
                }
                return instance;
            }
        }

        public IEnumerable<IslandConfig> IslasOrdenadas => islas.Where(i => i != null).OrderBy(i => i.orden);

        public IslandConfig GetIsland(string id) =>
            islas.FirstOrDefault(i => i != null && i.id == id);

        public IslandConfig GetPreviousIsland(IslandConfig isla) =>
            IslasOrdenadas.LastOrDefault(i => i.orden < isla.orden);

        public CharacterProfile GetCharacter(string nombre)
        {
            if (string.IsNullOrEmpty(nombre)) return null;
            return personajes.FirstOrDefault(p => p != null &&
                string.Equals(p.nombre, nombre, System.StringComparison.OrdinalIgnoreCase));
        }

        public Sprite GetPortrait(string nombre)
        {
            var p = GetCharacter(nombre);
            return p != null && p.retrato != null ? p.retrato : retratoPorDefecto;
        }

        public BadgeDefinition GetBadge(string id) => insignias.FirstOrDefault(b => b.id == id);
        public EmoteItem GetEmote(string id) => emoticonos.FirstOrDefault(e => e.id == id);
    }
}

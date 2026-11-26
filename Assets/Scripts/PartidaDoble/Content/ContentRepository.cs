using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>
    /// Carga los contenidos desde archivos de datos independientes del código fuente:
    /// retos (JSON), diálogos (.txt) y tutorial (.txt), en StreamingAssets/Contenido.
    /// Modificar esos archivos cambia el juego sin tocar el código (RF-17, RNF-05).
    /// </summary>
    public static class ContentRepository
    {
        private static ChallengeBank bank;
        private static Dictionary<string, ChallengeData> index;

        public static string ContentRoot => Path.Combine(Application.streamingAssetsPath, "Contenido");
        public static string DialoguesRoot => Path.Combine(ContentRoot, "Dialogos");

        public static ChallengeBank Bank
        {
            get
            {
                if (bank == null) LoadBank();
                return bank;
            }
        }

        public static int PointsPerChallenge => Bank.puntosPorReto;

        public static void LoadBank()
        {
            string path = Path.Combine(ContentRoot, PartidaDobleConfig.Instance.archivoRetos);
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                bank = JsonUtility.FromJson<ChallengeBank>(json) ?? new ChallengeBank();
            }
            catch (Exception e)
            {
                Debug.LogError($"[Partida Doble] No se pudo leer el archivo de retos '{path}': {e.Message}");
                bank = new ChallengeBank();
            }

            index = new Dictionary<string, ChallengeData>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in bank.retos)
            {
                if (r == null || string.IsNullOrEmpty(r.id)) continue;
                if (r.opciones == null || r.opciones.Length != 4)
                    Debug.LogWarning($"[Partida Doble] El reto '{r.id}' no tiene exactamente 4 opciones.");
                index[r.id] = r;
            }
        }

        public static void Reload()
        {
            bank = null;
            index = null;
        }

        public static ChallengeData GetChallenge(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (index == null) LoadBank();
            index.TryGetValue(id, out var r);
            if (r == null) Debug.LogWarning($"[Partida Doble] No existe el reto '{id}' en el archivo de retos.");
            return r;
        }

        /// <summary>
        /// Lee un archivo de diálogo. Formato: una intervención por línea, "Personaje: texto".
        /// Las líneas vacías y las que empiezan con # se ignoran.
        /// </summary>
        public static List<DialogueLine> LoadDialogue(string file)
        {
            var result = new List<DialogueLine>();
            if (string.IsNullOrWhiteSpace(file)) return result;
            if (!file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) file += ".txt";
            string path = Path.Combine(DialoguesRoot, file);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[Partida Doble] No existe el archivo de diálogo '{path}'.");
                return result;
            }

            foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int sep = line.IndexOf(':');
                if (sep > 0 && sep < 40)
                    result.Add(new DialogueLine(line.Substring(0, sep).Trim(), line.Substring(sep + 1).Trim()));
                else
                    result.Add(new DialogueLine("", line));
            }
            return result;
        }

        /// <summary>Tutorial: páginas separadas por una línea "---"; la primera línea de cada página es el título.</summary>
        public static List<TutorialPage> LoadTutorial()
        {
            var pages = new List<TutorialPage>();
            string path = Path.Combine(ContentRoot, PartidaDobleConfig.Instance.archivoTutorial);
            if (!File.Exists(path))
            {
                pages.Add(new TutorialPage { titulo = "Tutorial", texto = "No se encontró el archivo del tutorial." });
                return pages;
            }

            string all = File.ReadAllText(path, Encoding.UTF8).Replace("\r", "");
            foreach (var block in all.Split(new[] { "\n---\n", "\n---" }, StringSplitOptions.None))
            {
                string b = block.Trim();
                if (b.Length == 0) continue;
                int nl = b.IndexOf('\n');
                if (nl < 0) pages.Add(new TutorialPage { titulo = b, texto = "" });
                else pages.Add(new TutorialPage { titulo = b.Substring(0, nl).Trim(), texto = b.Substring(nl + 1).Trim() });
            }
            return pages;
        }
    }
}

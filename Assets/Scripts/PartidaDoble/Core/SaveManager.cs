using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Progreso del usuario. No contiene datos personales (RNF-04).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int puntos;
        public List<string> retosCompletados = new List<string>();
        public List<string> islasHabilitadas = new List<string>();
        public List<string> islasConErrores = new List<string>();
        public List<string> islasVisitadas = new List<string>();
        public List<string> emoticonos = new List<string>();
        public string emoticonoEquipado = "";
        public List<string> insignias = new List<string>();
        public string islaActual = "";
        public bool tienePosicion;
        public float posX;
        public float posY;
        public bool tieneBote;
        public float boteX;
        public float boteY;
        public string fechaGuardado = "";
    }

    /// <summary>
    /// Gestor de guardado (Singleton). Escribe primero en un archivo temporal y lo reemplaza
    /// por el definitivo solo cuando la escritura terminó, para no perder la versión anterior
    /// si la escritura se interrumpe.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private const string FileName = "partida.json";
        private static SaveManager instance;

        public static SaveManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[SaveManager]");
                    instance = go.AddComponent<SaveManager>();
                }
                return instance;
            }
        }

        public SaveData Data { get; private set; }
        public string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public bool HasSave => File.Exists(FilePath);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void NewGame()
        {
            Data = new SaveData();
        }

        public bool Load()
        {
            if (!HasSave)
            {
                Data = new SaveData();
                return false;
            }

            try
            {
                Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) ?? new SaveData();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Partida Doble] No se pudo leer la partida guardada: {e.Message}");
                Data = new SaveData();
                return false;
            }
        }

        public void Save()
        {
            if (Data == null) return;

            Data.fechaGuardado = DateTime.Now.ToString("s");
            string json = JsonUtility.ToJson(Data, true);
            string tmp = FilePath + ".tmp";

            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(tmp, json);

                if (File.Exists(FilePath))
                {
                    try
                    {
                        File.Replace(tmp, FilePath, null);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Delete(FilePath);
                        File.Move(tmp, FilePath);
                    }
                }
                else
                {
                    File.Move(tmp, FilePath);
                }

                GameEvents.RaiseGameSaved();
            }
            catch (Exception e)
            {
                Debug.LogError($"[Partida Doble] No se pudo guardar la partida: {e.Message}");
            }
        }

        public void DeleteSave()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (File.Exists(FilePath + ".tmp")) File.Delete(FilePath + ".tmp");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Partida Doble] No se pudo borrar la partida: {e.Message}");
            }
            Data = new SaveData();
        }
    }
}

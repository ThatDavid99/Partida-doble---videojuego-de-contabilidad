using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartidaDoble
{
    /// <summary>Estructura del archivo de retos (StreamingAssets/Contenido/retos.json).</summary>
    [Serializable]
    public class ChallengeBank
    {
        public int puntosPorReto = 100;
        public List<ChallengeData> retos = new List<ChallengeData>();
    }

    [Serializable]
    public class ChallengeData
    {
        public string id;
        public string isla;
        public string personaje;
        public string zona;
        public string situacion;
        public string pregunta;
        public string[] opciones;
        public string correcta;
        public string retroalimentacion;
        public float tiempoLimite;
        [UnityEngine.Tooltip("Dinámica del reto: seleccion, persecucion, busqueda, lluvia o clasificacion.")]
        public string dinamica;

        public int IndiceCorrecto
        {
            get
            {
                if (string.IsNullOrEmpty(correcta)) return 0;
                return char.ToUpperInvariant(correcta.Trim()[0]) - 'A';
            }
        }

        public bool TieneTiempoLimite => tiempoLimite > 0f;

        public string Dinamica => string.IsNullOrWhiteSpace(dinamica) ? "seleccion" : dinamica.Trim().ToLowerInvariant();
    }

    public struct DialogueLine
    {
        public string personaje;
        public string texto;

        public DialogueLine(string personaje, string texto)
        {
            this.personaje = personaje;
            this.texto = texto;
        }
    }

    [Serializable]
    public class EmoteItem
    {
        public string id;
        public string nombre;
        public int costo;
        public Sprite icono;
    }

    [Serializable]
    public class BadgeDefinition
    {
        public string id;
        public string nombre;
        [TextArea] public string descripcion;
        public Sprite icono;
    }

    [Serializable]
    public class CharacterProfile
    {
        public string nombre;
        public Sprite retrato;
    }

    [Serializable]
    public class TutorialPage
    {
        public string titulo;
        public string texto;
    }
}

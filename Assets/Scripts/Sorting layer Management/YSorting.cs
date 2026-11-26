using UnityEngine;

/// <summary>
/// Orden de dibujo por profundidad. En la capa "Player" (jugador, NPC, árboles, rocas, casas...)
/// el orden se calcula a partir de la base del sprite: lo que tiene la base más abajo se dibuja
/// delante. Así el jugador y los NPC pasan delante o detrás de la vegetación y entre ellos de
/// forma coherente. En las demás capas (por ejemplo "Ground", donde están el piso y los muebles)
/// se respeta el orden configurado en el Inspector.
/// </summary>
public class YSorting : MonoBehaviour
{
    private const string PlayerLayer = "Player";
    private const float Precision = 100f; // 1 unidad del mundo = 100 posiciones de orden

    [Tooltip("Si se asigna, el objeto se dibuja siempre justo por encima de ese otro (p. ej. el jugador dentro del bote).")]
    public YSorting dibujarSobre;
    [Tooltip("Ajuste fino del orden calculado.")]
    public int desplazamiento;

    private SpriteRenderer sr;
    private int baseOrder;

    public int CurrentOrder => sr != null ? sr.sortingOrder : 0;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseOrder = sr.sortingOrder;
    }

    void LateUpdate()
    {
        if (sr == null) return;

        if (sr.sortingLayerName != PlayerLayer)
        {
            sr.sortingOrder = baseOrder;
            return;
        }

        if (dibujarSobre != null)
        {
            // El objeto de referencia puede actualizarse después en este mismo fotograma,
            // así que se calcula su orden directamente.
            sr.sortingOrder = dibujarSobre.ComputeOrder() + 1 + desplazamiento;
            return;
        }

        sr.sortingOrder = ComputeOrder() + desplazamiento;
    }

    public int ComputeOrder()
    {
        if (sr == null) return 0;
        return Mathf.Clamp(-Mathf.RoundToInt(sr.bounds.min.y * Precision), -32000, 32000);
    }
}

using UnityEngine;

/// <summary>
/// Zona de oclusión de un objeto (árbol, casa, roca...). El objeto se vuelve semitransparente
/// solo cuando los pies del personaje superan cierta altura de su sprite (35 % desde la base,
/// justo por encima del colisionador del tronco), lo que simula que está detrás de él.
/// </summary>
public class OcclusionTrigger : MonoBehaviour
{
    [Tooltip("Altura del sprite, medida desde su base, que deben superar los pies del personaje para que el objeto se vuelva transparente (0.35 = 35 %).")]
    [Range(0f, 1f)] public float umbral = 0.35f;

    private IFadeable fadeable;
    private SpriteRenderer target;
    private Collider2D playerFeet;
    private int contacts;
    private bool faded;

    void Awake()
    {
        // Busca IFadeable en el padre (el objeto que se vuelve transparente)
        fadeable = GetComponentInParent<IFadeable>();
        target = (fadeable as Component) != null ? ((Component)fadeable).GetComponent<SpriteRenderer>() : null;
    }

    /// <summary>Altura (en el mundo) a partir de la cual el personaje está detrás del objeto.</summary>
    private float ThresholdY => target != null ? target.bounds.min.y + target.bounds.size.y * umbral : transform.position.y;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        contacts++;
        if (playerFeet == null) playerFeet = FindFeet(other);
        Evaluate();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Evaluate();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        contacts = Mathf.Max(0, contacts - 1);
        if (contacts == 0) SetFaded(false);
    }

    private void Evaluate()
    {
        if (playerFeet == null) return;
        SetFaded(playerFeet.bounds.min.y > ThresholdY);
    }

    private void SetFaded(bool value)
    {
        if (faded == value) return;
        faded = value;
        if (value) fadeable?.FadeOut();
        else fadeable?.FadeIn();
    }

    /// <summary>Colisionador sólido del personaje: su borde inferior marca la posición de los pies.</summary>
    private static Collider2D FindFeet(Collider2D other)
    {
        var root = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
        foreach (var c in root.GetComponentsInChildren<Collider2D>())
            if (!c.isTrigger) return c;
        return other;
    }
}

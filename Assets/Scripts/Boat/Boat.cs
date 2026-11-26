using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using PartidaDoble;

public class Boat : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────
    [Header("Movement")]
    [SerializeField] private float speed            = 3f;
    [SerializeField] private float rotationDeadzone = 0.1f;

    [Header("Interaction")]
    [SerializeField] private float   interactionDistance      = 2f;
    [SerializeField] private Vector3 playerSeatOffset         = new(-0.05f, 0.2f, 0);
    [SerializeField] private Vector3 playerSeatOffsetFlipped  = new(0.05f, 0.2f, 0);

    [Header("Pier Detection")]
    [SerializeField] private float pierDetectionRadius = 2f;
    [SerializeField] private float pierDockRadius      = 1.5f;

    [Header("UI")]
    [SerializeField] private GameObject enterPrompt;
    [SerializeField] private float      promptShiftX = 0.18f;

    // ── Private state ────────────────────────────────────────────
    private Rigidbody2D    boatRb;
    private Rigidbody2D    playerRb;
    private Transform      player;
    private Animator       boatAnimator;
    private Animator       playerAnimator;
    private PlayerMovement playerMovement;
    private YSorting       boatSorting;
    private YSorting       playerSorting;

    private bool isOccupied  = false;
    private bool facingRight = false;

    private Quaternion promptInitialRotation;
    private Vector3    promptInitialLocalPos;

    // ── Estado público (guía de navegación) ─────────────────────
    public bool IsOccupied => isOccupied;
    public bool CanDisembark => isOccupied && GetDockedPier() != null;
    public bool DockedIslandLocked
    {
        get
        {
            var pier = GetDockedPier();
            var gate = pier != null ? pier.GetComponentInParent<IslandGate>() : null;
            return gate != null && gate.IsLocked;
        }
    }

    // ── Unity ────────────────────────────────────────────────────
    void Awake()
    {
        boatRb       = GetComponent<Rigidbody2D>();
        boatAnimator = GetComponent<Animator>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            Debug.LogError("[Boat] No se encontró un objeto con tag 'Player'.");
            enabled = false;
            return;
        }

        // Orden de dibujo: dentro del bote, el jugador siempre se dibuja sobre él.
        if (!TryGetComponent(out boatSorting)) boatSorting = gameObject.AddComponent<YSorting>();
        if (!playerObj.TryGetComponent(out playerSorting)) playerSorting = playerObj.AddComponent<YSorting>();

        player         = playerObj.transform;
        playerRb       = playerObj.GetComponent<Rigidbody2D>();
        playerMovement = playerObj.GetComponent<PlayerMovement>();
        playerAnimator = playerObj.GetComponent<Animator>();

        if (enterPrompt != null)
        {
            promptInitialRotation = enterPrompt.transform.rotation;
            promptInitialLocalPos = enterPrompt.transform.localPosition;
        }
    }

    void Update()
    {
        // Solo responde durante la exploración (no en diálogos, retos, tienda ni pausa).
        var gm = GameManager.Instance;
        bool exploring = gm != null && gm.CanInteract;
        if (!exploring)
        {
            if (enterPrompt != null) enterPrompt.SetActive(false);
            if (isOccupied) boatRb.linearVelocity = Vector2.zero;
            return;
        }

        UpdatePromptVisibility();

        if (Keyboard.current.eKey.wasPressedThisFrame)
            TryInteract();

        if (isOccupied)
        {
            HandleMovement();
            UpdateSeatPosition();
        }
    }

    // ── Interaction ──────────────────────────────────────────────
    private void TryInteract()
    {
        if (!isOccupied) TryEnter();
        else             TryExit();
    }

    private void TryEnter()
    {
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > interactionDistance) return;
        if (!IsPlayerNearPier())            return;

        EnterBoat();
    }

    private void TryExit()
    {
        GameObject dockedPier = GetDockedPier();
        if (dockedPier == null) return;

        // No se puede desembarcar en una isla que aún no está habilitada (RF-04).
        var gate = dockedPier.GetComponentInParent<IslandGate>();
        if (gate != null && gate.IsLocked)
        {
            gate.NotifyBlocked();
            return;
        }

        ExitBoat(dockedPier);
    }

    private void EnterBoat()
    {
        isOccupied             = true;
        player.SetParent(transform);
        playerRb.simulated     = false;
        playerMovement.enabled = false;
        if (playerSorting != null) playerSorting.dibujarSobre = boatSorting;

        if (playerAnimator != null)
        {
            playerAnimator.SetFloat("Speed",      0f);
            playerAnimator.SetFloat("Horizontal", 0f);
            playerAnimator.SetFloat("Vertical",   0f);
        }

        UpdateSeatPosition();
    }

    private void ExitBoat(GameObject pier)
    {
        isOccupied             = false;
        player.SetParent(null);
        playerRb.simulated     = true;
        playerMovement.enabled = true;
        if (playerSorting != null) playerSorting.dibujarSobre = null;
        player.position        = GetSpawnPoint(pier);
        boatRb.linearVelocity  = Vector2.zero;
    }

    // ── Movement ─────────────────────────────────────────────────
    private void HandleMovement()
    {
        float h = GetAxis(Keyboard.current.dKey, Keyboard.current.aKey);
        float v = GetAxis(Keyboard.current.wKey, Keyboard.current.sKey);

        boatRb.linearVelocity = new Vector2(h, v) * speed;

        if (Mathf.Abs(h) > rotationDeadzone)
            UpdateFacing(h > 0f);
    }

    private void UpdateFacing(bool shouldFaceRight)
    {
        if (facingRight == shouldFaceRight) return;

        facingRight            = shouldFaceRight;
        float angleY           = facingRight ? 180f : 0f;
        transform.rotation     = Quaternion.Euler(0f, angleY, 0f);

        UpdatePromptTransform();
        UpdateSeatPosition();
    }

    // ── Position ─────────────────────────────────────────────────
    private void UpdateSeatPosition()
    {
        Vector3 offset  = facingRight ? playerSeatOffset : playerSeatOffsetFlipped;
        player.position = transform.position + offset;
        player.rotation = Quaternion.identity;
    }

    // ── Pier helpers ─────────────────────────────────────────────
    private bool IsPlayerNearPier()
    {
        foreach (GameObject pier in GameObject.FindGameObjectsWithTag("Pier"))
        {
            if (Vector2.Distance(player.position, pier.transform.position) < pierDetectionRadius)
                return true;
        }
        return false;
    }

    private GameObject GetDockedPier()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, pierDockRadius);
        foreach (Collider2D col in hits)
        {
            if (col.CompareTag("Pier"))
                return col.gameObject;
        }
        return null;
    }

    private Vector3 GetSpawnPoint(GameObject pier)
    {
        Transform spawnPoint = pier.transform.Find("SpawnPoint");
        return spawnPoint != null ? spawnPoint.position : pier.transform.position;
    }

    // ── UI ───────────────────────────────────────────────────────
    private void UpdatePromptVisibility()
    {
        if (enterPrompt == null) return;

        float distance = Vector2.Distance(transform.position, player.position);
        bool  canEnter = !isOccupied
                      && distance < interactionDistance
                      && IsPlayerNearPier();

        enterPrompt.SetActive(canEnter);
    }

    private void UpdatePromptTransform()
    {
        if (enterPrompt == null) return;

        enterPrompt.transform.rotation      = promptInitialRotation;
        float shiftX                        = facingRight ? 0f : -promptShiftX;
        enterPrompt.transform.localPosition = promptInitialLocalPos + new Vector3(shiftX, 0f, 0f);
    }

    // ── Helpers ──────────────────────────────────────────────────
    private static float GetAxis(ButtonControl positive, ButtonControl negative)
        => (positive.isPressed ? 1f : 0f) - (negative.isPressed ? 1f : 0f);

    // ── Gizmos ───────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, pierDetectionRadius);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, pierDockRadius);

        Gizmos.color = Color.magenta;
        foreach (GameObject pier in GameObject.FindGameObjectsWithTag("Pier"))
        {
            Transform sp = pier.transform.Find("SpawnPoint");
            if (sp == null) continue;
            Gizmos.DrawWireSphere(sp.position, 0.3f);
            Gizmos.DrawLine(pier.transform.position, sp.position);
        }
    }
}
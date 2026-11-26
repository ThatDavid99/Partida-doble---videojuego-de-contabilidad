using UnityEngine;
using UnityEngine.InputSystem;
using PartidaDoble;

/// <summary>Desplazamiento del personaje principal por el mapa de islas (RF-03).</summary>
public class PlayerMovement : MonoBehaviour
{
    public static PlayerMovement instance;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3f;

    private Vector2 movement;
    private Rigidbody2D rb;
    private Animator animator;

    private static readonly int Horizontal = Animator.StringToHash("Horizontal");
    private static readonly int Vertical = Animator.StringToHash("Vertical");
    private static readonly int Speed = Animator.StringToHash("Speed");

    private void Awake()
    {
        instance = this;
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        var kb = Keyboard.current;
        if (gm == null || !gm.CanPlayerMove || kb == null)
        {
            movement = Vector2.zero;
            SetAnimation(Vector2.zero, 0f);
            return;
        }

        float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        movement = new Vector2(x, y).normalized;

        SetAnimation(movement, rb != null ? rb.linearVelocity.magnitude : 0f);
    }

    private void SetAnimation(Vector2 dir, float speed)
    {
        if (animator == null) return;
        animator.SetFloat(Horizontal, dir.x);
        animator.SetFloat(Vertical, dir.y);
        animator.SetFloat(Speed, speed);
    }

    private void FixedUpdate()
    {
        if (rb != null) rb.linearVelocity = movement * moveSpeed;
    }

    private void OnDisable()
    {
        movement = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}

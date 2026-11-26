using UnityEngine;

[RequireComponent(typeof(Animator))]
public class NPCMover : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float arrivalThreshold = 0.05f;

    private Animator animator;

    public float MoveSpeed => moveSpeed;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public bool MoveTowards(Vector2 target)
    {
        Vector2 current = transform.position;
        Vector2 direction = (target - current).normalized;
        float distance = Vector2.Distance(current, target);

        UpdateAnimation(direction, 1f);

        transform.position = Vector2.MoveTowards(
            current,
            target,
            moveSpeed * Time.deltaTime
        );

        if (distance <= arrivalThreshold)
        {
            transform.position = target;
            return true;
        }

        return false;
    }

    public void StopMovement()
    {
        UpdateAnimation(Vector2.zero, 0f);
    }

    private void UpdateAnimation(Vector2 direction, float speed)
    {
        animator.SetFloat("Horizontal", direction.x);
        animator.SetFloat("Vertical",   direction.y);
        animator.SetFloat("Speed",      speed);
    }
}
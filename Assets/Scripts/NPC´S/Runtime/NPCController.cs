using UnityEngine;

[RequireComponent(typeof(NPCMover))]
public class NPCController : MonoBehaviour
{
    [Header("Path")]
    [SerializeField] private WaypointPath waypointPath;
    [SerializeField] private Vector2 pathOffset = Vector2.zero;

    private NPCMover mover;
    private NPCState currentState = NPCState.Moving;

    private int currentIndex = 0;
    private int direction = 1;
    private float waitTimer = 0f;

    void Awake()
    {
        mover = GetComponent<NPCMover>();
    }

    void Start()
    {
        if (waypointPath == null || waypointPath.Count == 0)
        {
            currentState = NPCState.Idle;
            return;
        }

        transform.position = GetWorldPoint(0);
    }

    void Update()
    {
        // Durante las cinemáticas de los retos los habitantes se quedan quietos.
        if (PartidaDoble.Cinematic.Active)
        {
            mover.StopMovement();
            return;
        }

        switch (currentState)
        {
            case NPCState.Moving:  HandleMoving();  break;
            case NPCState.Waiting: HandleWaiting(); break;
            case NPCState.Idle:                     break;
        }
    }

    private void HandleMoving()
    {
        bool arrived = mover.MoveTowards(GetWorldPoint(currentIndex));

        if (arrived)
        {
            mover.StopMovement();
            currentState = NPCState.Waiting;
            waitTimer = waypointPath.GetWaitTime(currentIndex);
        }
    }

    private void HandleWaiting()
    {
        waitTimer -= Time.deltaTime;
        if (waitTimer > 0f) return;

        AdvanceWaypoint();
        currentState = NPCState.Moving;
    }

    private void AdvanceWaypoint()
    {
        if (waypointPath.pingPong)
        {
            currentIndex += direction;

            if (currentIndex >= waypointPath.Count - 1) direction = -1;
            else if (currentIndex <= 0)                 direction =  1;
        }
        else if (waypointPath.loop)
        {
            currentIndex = (currentIndex + 1) % waypointPath.Count;
        }
        else
        {
            currentIndex = Mathf.Min(currentIndex + 1, waypointPath.Count - 1);
            if (currentIndex == waypointPath.Count - 1)
                currentState = NPCState.Idle;
        }
    }

    private Vector2 GetWorldPoint(int index)
    {
        return waypointPath.GetPoint(index) + pathOffset;
    }

    public void SetPath(WaypointPath newPath, bool teleportToStart = false)
    {
        waypointPath  = newPath;
        currentIndex  = 0;
        direction     = 1;
        currentState  = newPath != null ? NPCState.Moving : NPCState.Idle;

        if (teleportToStart && newPath != null)
            transform.position = GetWorldPoint(0);
    }

    public void SetIdle() => currentState = NPCState.Idle;
    public void Resume()  => currentState = NPCState.Moving;

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (waypointPath == null || waypointPath.Count == 0) return;

        Gizmos.color = Color.yellow;

        for (int i = 0; i < waypointPath.Count; i++)
        {
            Vector2 wp = waypointPath.GetPoint(i) + pathOffset;
            Gizmos.DrawWireSphere(wp, 0.2f);

            int next = waypointPath.pingPong
                ? Mathf.Clamp(i + 1, 0, waypointPath.Count - 1)
                : (i + 1) % waypointPath.Count;

            if (next != i)
            {
                Vector2 wpNext = waypointPath.GetPoint(next) + pathOffset;
                Gizmos.DrawLine(wp, wpNext);
            }
        }

        if (Application.isPlaying && currentState == NPCState.Moving)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, GetWorldPoint(currentIndex));
        }
    }
#endif
}
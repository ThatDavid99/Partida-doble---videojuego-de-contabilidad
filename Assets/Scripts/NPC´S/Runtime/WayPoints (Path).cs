using UnityEngine;

[CreateAssetMenu(fileName = "New Waypoint Path", menuName = "NPC/Waypoint Path")]
public class WaypointPath : ScriptableObject
{
    [System.Serializable]
    public class Waypoint
    {
        public Vector2 position;
        public float waitTime = 1.5f;
    }

    [Header("Waypoints")]
    public Waypoint[] points;

    [Header("Settings")]
    public bool loop     = true;
    public bool pingPong = false;

    public Vector2 GetPoint(int index)    => points[index % points.Length].position;
    public float   GetWaitTime(int index) => points[index % points.Length].waitTime;
    public int     Count                  => points.Length;
}
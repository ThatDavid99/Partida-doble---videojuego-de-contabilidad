#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(WaypointPath))]
public class WaypointPathEditor : Editor
{
    private WaypointPath path;

    void OnEnable()
    {
        path = (WaypointPath)target;
    }

    void OnSceneGUI()
    {
        if (path.points == null) return;

        Handles.color = Color.yellow;

        for (int i = 0; i < path.points.Length; i++)
        {
            Vector3 current = new Vector3(
                path.points[i].position.x,
                path.points[i].position.y, 0);

            EditorGUI.BeginChangeCheck();
            Vector3 newPos = Handles.FreeMoveHandle(
                current,
                0.2f,
                Vector3.zero,
                Handles.SphereHandleCap
            );

            Handles.Label(
                current + Vector3.up * 0.4f,
                $"  {i} ({path.points[i].waitTime}s)",
                EditorStyles.boldLabel
            );

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(path, "Move Waypoint");
                path.points[i].position = new Vector2(newPos.x, newPos.y);
                EditorUtility.SetDirty(path);
            }

            if (i < path.points.Length - 1)
            {
                Vector3 next = new Vector3(
                    path.points[i + 1].position.x,
                    path.points[i + 1].position.y, 0);

                Handles.DrawDottedLine(current, next, 4f);

                Vector3 mid = (current + next) / 2f;
                Handles.ArrowHandleCap(
                    0, mid,
                    Quaternion.LookRotation(next - current),
                    0.3f, EventType.Repaint
                );
            }

            if (path.loop && path.points.Length > 1)
            {
                Vector3 first = new Vector3(
                    path.points[0].position.x,
                    path.points[0].position.y, 0);
                Vector3 last = new Vector3(
                    path.points[path.points.Length - 1].position.x,
                    path.points[path.points.Length - 1].position.y, 0);

                Handles.color = Color.cyan;
                Handles.DrawDottedLine(last, first, 4f);
            }
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Selecciona este asset y edita los puntos arrastrándolos en la Scene View.",
            MessageType.Info);

        if (GUILayout.Button("+ Agregar Waypoint"))
        {
            Undo.RecordObject(path, "Add Waypoint");
            var list = new System.Collections.Generic.List<WaypointPath.Waypoint>(
                path.points ?? new WaypointPath.Waypoint[0]);

            Vector2 lastPos = list.Count > 0
                ? list[list.Count - 1].position
                : Vector2.zero;

            list.Add(new WaypointPath.Waypoint
            {
                position = lastPos + Vector2.right * 2f,
                waitTime = 1.5f
            });

            path.points = list.ToArray();
            EditorUtility.SetDirty(path);
        }

        if (path.points != null && path.points.Length > 0)
        {
            if (GUILayout.Button("- Quitar último Waypoint"))
            {
                Undo.RecordObject(path, "Remove Waypoint");
                var list = new System.Collections.Generic.List<WaypointPath.Waypoint>(path.points);
                list.RemoveAt(list.Count - 1);
                path.points = list.ToArray();
                EditorUtility.SetDirty(path);
            }
        }
    }
}
#endif
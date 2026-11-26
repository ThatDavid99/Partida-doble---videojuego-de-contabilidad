using UnityEngine;

public class LevitatingObject : MonoBehaviour
{
    [SerializeField] private float amplitude = 0.05f;
    [SerializeField] private float speed = 2f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        transform.position = startPosition + new Vector3(0, Mathf.Sin(Time.time * speed) * amplitude, 0);
    }
}
using UnityEngine;

public class OrbHazard : MonoBehaviour
{
    Vector3 startPosition;
    Vector2 moveAxis = Vector2.up;
    float moveDistance;
    float moveSpeed;

    public void Configure(Vector2 axis, float distance, float speed)
    {
        moveAxis = axis.normalized;
        moveDistance = distance;
        moveSpeed = speed;
        startPosition = transform.position;
    }

    void Update()
    {
        float offset = Mathf.Sin(Time.time * moveSpeed) * moveDistance;
        transform.position = startPosition + (Vector3)(moveAxis * offset);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out var character))
            character.GetHit(1);
    }
}

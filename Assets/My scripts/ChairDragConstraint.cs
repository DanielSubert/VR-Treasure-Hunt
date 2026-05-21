using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ChairDragConstraint : MonoBehaviour
{
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        // Keep Y position fixed to floor level
        Vector3 pos = rb.position;
        pos.y = 0.0f; // Adjust based on floor height
        rb.position = pos;

        // Optional: zero vertical velocity
        Vector3 velocity = rb.velocity;
        velocity.y = 0f;
        rb.velocity = velocity;
    }
}


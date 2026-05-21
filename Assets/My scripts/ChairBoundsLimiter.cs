using UnityEngine;

public class ChairInsideBoundsLimiter : MonoBehaviour
{
    public Collider tableCollider; // Assign in Inspector
    private Rigidbody rb;
    private Collider chairCollider;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        chairCollider = GetComponentInChildren<Collider>();
    }

    private void FixedUpdate()
    {
        ClampChairWithinTable();
    }

    private void ClampChairWithinTable()
    {
        Bounds tableBounds = tableCollider.bounds;
        Bounds chairBounds = chairCollider.bounds;

        Vector3 pos = transform.position;

        // Clamp position based on table bounds minus half the chair size
        float halfWidth = chairBounds.extents.x;
        float halfDepth = chairBounds.extents.z;

        pos.x = Mathf.Clamp(pos.x, tableBounds.min.x + halfWidth, tableBounds.max.x - halfWidth);
        pos.z = Mathf.Clamp(pos.z, tableBounds.min.z + halfDepth, tableBounds.max.z - halfDepth);

        // Apply clamped position
        transform.position = pos;

        // Optional: zero velocity to stop bouncing
        rb.velocity = Vector3.zero;
    }
}



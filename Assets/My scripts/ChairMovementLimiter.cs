using UnityEngine;

public class ChairMovementLimiter : MonoBehaviour
{
    private Rigidbody rb;

    // Movement axis config
    public bool allowX = false;
    public bool allowY = false;
    public bool allowZ = true;

    // Optional hard clamp limits
    public float minZ = -5f;
    public float maxZ = 5f;

    private Vector3 lastValidPosition;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        lastValidPosition = transform.position;
    }

    private void FixedUpdate()
    {
        Vector3 velocity = rb.velocity;

        if (!allowX) velocity.x = 0f;
        if (!allowY) velocity.y = 0f;
        if (!allowZ) velocity.z = 0f;

        rb.velocity = velocity;

        // Clamp within allowed Z range
        if (allowZ)
        {
            Vector3 pos = transform.position;
            pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
            transform.position = pos;
        }

        // Update last valid position
        lastValidPosition = transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("ChairStopper"))
        {
            Debug.Log("[ChairLimiter] Entered ChairStopper trigger — reverting movement.");
            rb.velocity = Vector3.zero;

            // Snap back to last safe spot
            transform.position = lastValidPosition;
        }
    }
}

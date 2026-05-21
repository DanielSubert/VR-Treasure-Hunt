using UnityEngine;

public class ChairAnchorLimiter : MonoBehaviour
{
    public Transform anchorPoint;      // ChairAnchor on wheels
    public Collider tableCollider;     // The table or boundary zone
    private Rigidbody rb;

    private Vector3 lastSafePosition;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        lastSafePosition = transform.position;
    }

    private void FixedUpdate()
    {
        if (IsAnchorWithinBounds())
        {
            // Save current position as valid
            lastSafePosition = transform.position;
        }
        else
        {
            // Anchor is outside: revert position
            Debug.Log("[ChairLimiter] Anchor left bounds — reverting to last safe position.");
            rb.velocity = Vector3.zero;
            transform.position = lastSafePosition;
        }
    }

    private bool IsAnchorWithinBounds()
    {
        return tableCollider.bounds.Contains(anchorPoint.position);
    }
}



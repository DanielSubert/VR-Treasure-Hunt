using UnityEngine;

public class IgnoreChairSurfaceCollisions : MonoBehaviour
{
    public Collider[] surfaceColliders; // Assign seat and backrest colliders here

    private void Start()
    {
        Collider[] chairColliders = GetComponentsInChildren<Collider>();

        foreach (var surface in surfaceColliders)
        {
            foreach (var chairCol in chairColliders)
            {
                // Skip if they're the same object
                if (surface == chairCol) continue;

                Physics.IgnoreCollision(surface, chairCol);
            }
        }
    }
}

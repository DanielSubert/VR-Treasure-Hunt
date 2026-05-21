using UnityEngine;

public class SeatSurfaceFollower : MonoBehaviour
{
    public Transform chairToFollow;

    private Vector3 initialOffset;

    void Start()
    {
        if (chairToFollow == null)
        {
            Debug.LogError("Chair to follow not assigned!");
            enabled = false;
            return;
        }

        // Store the initial offset in Y/Z (assume only X moves)
        initialOffset = transform.position - chairToFollow.position;
    }

    void LateUpdate()
    {
        // Only follow X position of the chair
        transform.position = new Vector3(
            chairToFollow.position.x,
            chairToFollow.position.y + initialOffset.y,
            chairToFollow.position.z + initialOffset.z
        );
    }
}


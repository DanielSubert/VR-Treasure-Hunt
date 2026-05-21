using UnityEngine;

public class SnapToTransform : MonoBehaviour
{
    public Transform target;

    [ContextMenu("Snap To Target (World)")]
    public void SnapToTargetWorld()
    {
        if (target == null)
        {
            Debug.LogError("[SnapToTransform] Target not assigned.");
            return;
        }
         
        // Set WORLD position/rotation exactly
        transform.position = target.position;
        transform.rotation = target.rotation;
    }
}

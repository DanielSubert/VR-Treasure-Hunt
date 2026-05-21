using UnityEngine;

[ExecuteAlways]
public class EnvironmentScaleAnchorLock : MonoBehaviour
{
    [Header("References")]
    public Transform environmentScaleRoot;   // Usually EnvironmentScaleRoot
    public Transform scaleAnchor;            // Scene root anchor (not parented)
    public Transform anchorFollower;         // Child inside the environment hierarchy

    [Header("Scale")]
    public float uniformScale = 1f;

    [ContextMenu("Apply Uniform Scale (Keep Anchor Fixed)")]
    public void ApplyScaleKeepAnchorFixed()
    {
        if (environmentScaleRoot == null || scaleAnchor == null || anchorFollower == null)
        {
            Debug.LogError("[EnvironmentScaleAnchorLock] Missing references.");
            return;
        }
         
        // 1) Apply the new scale
        environmentScaleRoot.localScale = Vector3.one * uniformScale;

        // 2) Compute how far the follower drifted from the anchor (world space)
        Vector3 delta = scaleAnchor.position - anchorFollower.position;

        // 3) Move the scale root back by that delta so the follower returns to the anchor
        environmentScaleRoot.position += delta;
    }

    [ContextMenu("Snap Follower To Anchor (World)")]
    public void SnapFollowerToAnchorWorld()
    {
        if (scaleAnchor == null || anchorFollower == null)
        {
            Debug.LogError("[EnvironmentScaleAnchorLock] Missing scaleAnchor or anchorFollower.");
            return;
        }

        anchorFollower.position = scaleAnchor.position;
        anchorFollower.rotation = scaleAnchor.rotation;
    }
}

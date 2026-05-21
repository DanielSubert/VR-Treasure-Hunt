using UnityEngine;

public class PositionDebugger : MonoBehaviour
{
    void Update()
    {
        Debug.Log($"[PositionDebugger] XR Rig at {transform.position}");
    }
}

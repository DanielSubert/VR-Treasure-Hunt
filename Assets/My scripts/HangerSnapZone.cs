using UnityEngine;

public class HangerSnapZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        var jacket = other.GetComponentInParent<NetworkedJacketReturn>();
        if (jacket != null) jacket.SetInsideHangerZone(true);
    }

    private void OnTriggerStay(Collider other)
    {
        var jacket = other.GetComponentInParent<NetworkedJacketReturn>();
        if (jacket != null) jacket.SetInsideHangerZone(true);
    }

    private void OnTriggerExit(Collider other)
    {
        var jacket = other.GetComponentInParent<NetworkedJacketReturn>();
        if (jacket != null) jacket.SetInsideHangerZone(false);
    }
}





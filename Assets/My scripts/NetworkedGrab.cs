using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(NetworkObject))]
public class NetworkedGrab : MonoBehaviour
{
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable;
    private NetworkObject networkObject;

    void Awake()
    {
        grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        networkObject = GetComponent<NetworkObject>();

        grabInteractable.selectEntered.AddListener(OnGrab);
    }

    private void OnGrab(SelectEnterEventArgs args)
{
    Debug.Log($"[{NetworkManager.Singleton.LocalClientId}] grabbing {gameObject.name}");

    if (!networkObject.IsOwner && networkObject.IsSpawned)
    {
        networkObject.ChangeOwnership(NetworkManager.Singleton.LocalClientId);
        Debug.Log($"Ownership transferred to {NetworkManager.Singleton.LocalClientId}");
    }
}
}


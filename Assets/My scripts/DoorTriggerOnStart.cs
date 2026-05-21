using Unity.Netcode;
using UnityEngine;
using DoorScript;

public class DoorTriggerOnStart : NetworkBehaviour
{
    private Door doorToOpen;

    private void Awake()
    {
        // Cache locally (exists on every client because it's a scene object)
        doorToOpen = GetComponentInChildren<Door>(true);
    }

    public override void OnNetworkSpawn()
    {
        // We only want the server to decide "door should open now"
        if (!IsServer) return;

        OpenDoorForEveryoneClientRpc();
    }

    [ClientRpc]
    private void OpenDoorForEveryoneClientRpc()
    {
        if (doorToOpen == null)
            doorToOpen = GetComponentInChildren<Door>(true);

        if (doorToOpen != null)
        {
            doorToOpen.OpenDoor();
        }
        else
        {
            Debug.LogWarning("[DoorTriggerOnStart] Door not found under: " + gameObject.name);
        }

        // Optional: notify any BasketTrigger(s) to switch UI mode.
        // We call all of them to avoid "wrong one" issues.
        BasketTrigger[] baskets = FindObjectsOfType<BasketTrigger>(true);
        foreach (var b in baskets)
            b.OnExperimentDoorOpened();

        Debug.Log("[DoorTriggerOnStart] Door opened on this client.");
    }
}



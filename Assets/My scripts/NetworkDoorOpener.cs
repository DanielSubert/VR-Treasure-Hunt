using UnityEngine;
using Unity.Netcode;
using DoorScript;

public class NetworkDoorOpener : NetworkBehaviour
{
    public Door doorToOpen;

    public override void OnNetworkSpawn()
    {
        if (IsLocalPlayer && doorToOpen != null)
        {
            OpenDoorServerRpc();
        }
    }

    [ServerRpc]
    private void OpenDoorServerRpc()
    {
        OpenDoorClientRpc();
    }

    [ClientRpc]
    private void OpenDoorClientRpc()
    {
        if (doorToOpen != null)
        {
            doorToOpen.OpenDoor();
        }
    }
}



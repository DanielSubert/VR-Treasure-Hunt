using UnityEngine;
using Unity.Netcode;

public class PlayerSpawnHandler : NetworkBehaviour
{
    private void OnEnable()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnDisable()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (IsServer && IsOwner)
        {
            var spawnMgr = FindObjectOfType<SpawnManager>();
            if (spawnMgr != null)
            {
                spawnMgr.SpawnLocalPlayerInLobby(NetworkObject);
            }
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            var spawnMgr = FindObjectOfType<SpawnManager>();
            if (spawnMgr != null)
            {
                spawnMgr.SpawnLocalPlayerInLobby(NetworkObject);
            }
        }
    }
}

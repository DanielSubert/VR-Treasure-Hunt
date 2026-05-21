using UnityEngine;
using Unity.Netcode;
using UnityEngine.XR.Interaction.Toolkit;

public class LobbyPlayerSpawner : MonoBehaviour
{
    public Transform lobbySpawnPoint;

    void Start()
{
    if (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsHost)
    {
        Debug.Log("[LobbyPlayerSpawner] Using VRMP spawn system.");

        GameObject playerObject = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject().gameObject;

        if (playerObject == null)
        {
            Debug.LogWarning("[LobbyPlayerSpawner] No player object found.");
            return;
        }

        Transform head = playerObject.transform.Find("Head");

        if (head != null)
        {
            Vector3 offset = head.position - playerObject.transform.position;

            playerObject.transform.position = lobbySpawnPoint.position - offset;
            playerObject.transform.rotation = lobbySpawnPoint.rotation;

            Debug.Log($"[LobbyPlayerSpawner] Moved network player to: {playerObject.transform.position}");
        }
        else
        {
            Debug.LogWarning("[LobbyPlayerSpawner] Could not find Head on player.");
        }
    }
}

}

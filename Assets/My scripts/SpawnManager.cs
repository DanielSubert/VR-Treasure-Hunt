using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class SpawnManager : MonoBehaviour
{
    [Header("Lobby Spawn Points (for waiting room)")]
    public Transform[] lobbySpawnPoints;

    [Header("Gameplay / Experimental Room Spawn Points")]
    public Transform[] gameplaySpawnPoints;

    private int lobbyNextIndex = 0;
    private int gameNextIndex = 0;

    public Vector3 GetLobbySpawnPosition()
    {
        if (lobbySpawnPoints == null || lobbySpawnPoints.Length == 0)
        {
            Debug.LogWarning("No lobby spawn points defined!");
            return Vector3.zero;
        }

        var t = lobbySpawnPoints[lobbyNextIndex % lobbySpawnPoints.Length];
        lobbyNextIndex++;
        return t.position;
    }

    public Vector3 GetGameSpawnPosition()
    {
        if (gameplaySpawnPoints == null || gameplaySpawnPoints.Length == 0)
        {
            Debug.LogWarning("No gameplay spawn points defined!");
            return Vector3.zero;
        }

        var t = gameplaySpawnPoints[gameNextIndex % gameplaySpawnPoints.Length];
        gameNextIndex++;
        return t.position;
    }

    public void SpawnLocalPlayerInLobby(NetworkObject player)
    {
        var pos = GetLobbySpawnPosition();
        player.transform.position = pos;
        player.transform.rotation = Quaternion.identity;
    }

    public void SpawnLocalPlayerInGame(NetworkObject player)
    {
        var pos = GetGameSpawnPosition();
        player.transform.position = pos;
        player.transform.rotation = Quaternion.identity;
    }
}

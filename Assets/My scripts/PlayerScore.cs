using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerScore : NetworkBehaviour
{
    // Everyone can read; only server can write
    public NetworkVariable<int> Score =
        new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // Server-side duplicate protection
    private readonly HashSet<ulong> _serverProcessedTreasureIds = new();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Score.Value = 0;

            // NEW: initialize controller scoreboard too (safe even if not running yet)
            if (ExperimentController.Instance != null)
                ExperimentController.Instance.SetScoreForClient_Server(OwnerClientId, Score.Value);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void SubmitTreasureServerRpc(ulong treasureNetworkObjectId, ServerRpcParams rpcParams = default)
    {
        // Validate experiment state on the server
        if (ExperimentController.Instance == null) return;
        if (ExperimentController.Instance.State.Value != ExperimentState.Running) return;

        // Find the cube NetworkObject on the server
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(treasureNetworkObjectId, out var netObj))
            return;

        if (netObj == null || !netObj.IsSpawned)
            return;

        // Duplicate protection
        if (_serverProcessedTreasureIds.Contains(treasureNetworkObjectId))
            return;

        _serverProcessedTreasureIds.Add(treasureNetworkObjectId);

        // Score belongs to THIS player object
        Score.Value += 1;

        // NEW: mirror to authoritative scoreboard on the server
        ExperimentController.Instance.SetScoreForClient_Server(OwnerClientId, Score.Value);

        Debug.Log($"[EXPERIMENT] PlayerScore now = {Score.Value} | ScoredForClientId = {OwnerClientId}");

        // Increment global collected count (ends when 10 reached)
        ExperimentController.Instance.NotifyExperimentCubeCollected();

        // Despawn cube network-wide
        StartCoroutine(DespawnAfterSmallDelay(netObj));
    }

    private IEnumerator DespawnAfterSmallDelay(NetworkObject treasureNetObj)
    {
        yield return null;
        yield return null;

        if (treasureNetObj != null && treasureNetObj.IsSpawned)
        {
            treasureNetObj.transform.SetParent(null);
            treasureNetObj.Despawn(true);
        }
    }
}


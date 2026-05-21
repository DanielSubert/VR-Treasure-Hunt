using Unity.Netcode;
using UnityEngine;

public class PlayerRootFinder : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("[PlayerRootFinder] Start() running.");
        InvokeRepeating(nameof(TryPrint), 0.5f, 1.0f);
    }

    private void TryPrint()
    {
        if (NetworkManager.Singleton == null) return;
        if (!NetworkManager.Singleton.IsClient) return;

        // Preferred: PlayerObject (if template spawns it that way)
        var localClient = NetworkManager.Singleton.LocalClient;
        if (localClient != null && localClient.PlayerObject != null)
        {
            var po = localClient.PlayerObject;
            Debug.Log($"[PlayerRootFinder] PlayerObject='{po.name}' NetId={po.NetworkObjectId} Owner={po.OwnerClientId}");
            Debug.Log($"[PlayerRootFinder] Path: {GetPath(po.transform)}");
            CancelInvoke(nameof(TryPrint));
            return;
        }

        // Backup: list anything owned by me (we stop after we find at least one)
        ulong localId = NetworkManager.Singleton.LocalClientId;
        foreach (var kvp in NetworkManager.Singleton.SpawnManager.SpawnedObjects)
        {
            var no = kvp.Value;
            if (no == null) continue;

            if (no.OwnerClientId == localId)
            {
                Debug.Log($"[PlayerRootFinder] Owned-by-me candidate: '{no.name}' NetId={no.NetworkObjectId}");
                Debug.Log($"[PlayerRootFinder] Path: {GetPath(no.transform)}");
                // don't CancelInvoke here; it might list something small first and we want the best candidate
            }
        }
    }

    private string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}


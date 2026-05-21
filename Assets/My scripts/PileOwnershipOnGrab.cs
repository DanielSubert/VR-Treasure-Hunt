using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(XRGrabInteractable))]
public class PileOwnershipOnGrab : NetworkBehaviour
{
    [Header("Which objects to include in the pile handoff")]
    [Tooltip("Only objects on these layers will be considered as 'other books'.")]
    [SerializeField] private LayerMask bookLayerMask = ~0;

    [Tooltip("How far to search for other books to hand off ownership to.")]
    [SerializeField] private float radius = 0.25f;

    [Tooltip("Max number of nearby books to transfer (safety cap).")]
    [SerializeField] private int maxNeighbors = 8;

    [Header("Ownership behavior")]
    [Tooltip("If true, returns ownership of neighbors to the server (host) when released.")]
    [SerializeField] private bool returnToServerOnRelease = true;
     
    private XRGrabInteractable grab;
    private NetworkObject selfNO;

    // Track which neighbors we transferred so we can return them later
    private readonly List<ulong> transferredNeighborIds = new();

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        selfNO = GetComponent<NetworkObject>();
    }

    private void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    private void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return;

        // Determine which client is doing the grabbing (the local player on this machine)
        ulong grabbingClientId = NetworkManager.Singleton.LocalClientId;

        // Find nearby books (including potentially the one above)
        var hits = Physics.OverlapSphere(transform.position, radius, bookLayerMask, QueryTriggerInteraction.Ignore);

        transferredNeighborIds.Clear();

        int count = 0;
        foreach (var col in hits)
        {
            if (count >= maxNeighbors) break;
            if (col == null) continue;

            var neighborNO = col.GetComponentInParent<NetworkObject>();
            if (neighborNO == null || !neighborNO.IsSpawned) continue;
            if (neighborNO == selfNO) continue;

            // Only transfer other networked rigidbodies (books)
            // (Optional: you can also check a tag "Book" here if you want.)
            if (!neighborNO.TryGetComponent<Rigidbody>(out _))
                continue;

            transferredNeighborIds.Add(neighborNO.NetworkObjectId);
            count++;
        }

        if (transferredNeighborIds.Count > 0)
        {
            TransferNeighborsOwnershipServerRpc(grabbingClientId, transferredNeighborIds.ToArray());
        }
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (!returnToServerOnRelease)
            return;

        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return;

        if (transferredNeighborIds.Count > 0)
        {
            // Return to server/host ownership (ClientId 0)
            ReturnNeighborsOwnershipServerRpc(transferredNeighborIds.ToArray());
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void TransferNeighborsOwnershipServerRpc(ulong newOwnerClientId, ulong[] neighborNetworkObjectIds)
    {
        if (NetworkManager.Singleton == null) return;

        foreach (var netId in neighborNetworkObjectIds)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(netId, out var neighborNO))
                continue;

            if (neighborNO == null || !neighborNO.IsSpawned)
                continue;

            // Transfer ownership so the grabbing client simulates its physics (not kinematic there)
            neighborNO.ChangeOwnership(newOwnerClientId);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void ReturnNeighborsOwnershipServerRpc(ulong[] neighborNetworkObjectIds)
    {
        if (NetworkManager.Singleton == null) return;

        foreach (var netId in neighborNetworkObjectIds)
        {
            if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(netId, out var neighborNO))
                continue;

            if (neighborNO == null || !neighborNO.IsSpawned)
                continue;

            // Return to server/host to keep things consistent between interactions
            neighborNO.ChangeOwnership(0);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endif
}

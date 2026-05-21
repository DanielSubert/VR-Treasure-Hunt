using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(XRGrabInteractable))]
public class NetworkedGrab_MP : NetworkBehaviour
{
    [Header("Ownership")]
    [SerializeField] private bool returnOwnershipToServerOnRelease = true;

    [Tooltip("Other NetworkObjects that should change ownership together with this one (e.g., cube inside a box).")]
    [SerializeField] private NetworkObject[] linkedNetworkObjects;

    [Header("Physics Authority")]
    [Tooltip(
        "If TRUE: this object only becomes dynamic while THIS object is actually being held (isSelected).\n" +
        "This prevents linked objects like pillows from turning dynamic just because ownership changed.\n\n" +
        "If FALSE: owner always simulates physics (old behavior). Useful for fixedjoint-linked objects that must follow the grabbed object via physics."
    )]
    [SerializeField] private bool simulateOnlyWhileGrabbed = true;

    private XRGrabInteractable grabInteractable;
    private NetworkObject netObj;
    private Rigidbody rb;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        netObj = GetComponent<NetworkObject>();
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn() => ApplyPhysicsAuthorityState();
    public override void OnGainedOwnership() => ApplyPhysicsAuthorityState();
    public override void OnLostOwnership() => ApplyPhysicsAuthorityState();

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrab);
            grabInteractable.selectExited.AddListener(OnRelease);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnGrab);
            grabInteractable.selectExited.RemoveListener(OnRelease);
        }
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        if (!IsClient) return;
        if (netObj == null || !netObj.IsSpawned) return;

        // If already owner, just update physics for "held" state.
        if (IsOwner)
        {
            ApplyPhysicsAuthorityState();
            return;
        }

        // Request ownership for this + linked objects.
        ulong[] ids = BuildLinkedObjectIdArray(includeSelf: true);
        RequestOwnershipForManyServerRpc(ids);
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        // Update physics first (no longer held)
        ApplyPhysicsAuthorityState();

        if (!returnOwnershipToServerOnRelease) return;
        if (!IsClient) return;
        if (netObj == null || !netObj.IsSpawned) return;
        if (!IsOwner) return;

        ulong[] ids = BuildLinkedObjectIdArray(includeSelf: true);
        ReturnOwnershipForManyToServerServerRpc(ids);
    }

    private void ApplyPhysicsAuthorityState()
    {
        if (rb == null) return;

        bool isActuallyGrabbed = grabInteractable != null && grabInteractable.isSelected;

        bool shouldSimulatePhysics =
            IsOwner && (!simulateOnlyWhileGrabbed || isActuallyGrabbed);

        rb.isKinematic = !shouldSimulatePhysics;
        rb.useGravity = shouldSimulatePhysics;
    }

    private ulong[] BuildLinkedObjectIdArray(bool includeSelf)
    {
        int count = includeSelf ? 1 : 0;

        if (linkedNetworkObjects != null)
        {
            for (int i = 0; i < linkedNetworkObjects.Length; i++)
            {
                if (linkedNetworkObjects[i] != null && linkedNetworkObjects[i].IsSpawned)
                    count++;
            }
        }

        ulong[] ids = new ulong[count];
        int idx = 0;

        if (includeSelf)
            ids[idx++] = netObj.NetworkObjectId;

        if (linkedNetworkObjects != null)
        {
            for (int i = 0; i < linkedNetworkObjects.Length; i++)
            {
                NetworkObject n = linkedNetworkObjects[i];
                if (n != null && n.IsSpawned)
                    ids[idx++] = n.NetworkObjectId;
            }
        }

        return ids;
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestOwnershipForManyServerRpc(ulong[] networkObjectIds, ServerRpcParams rpcParams = default)
    {
        if (networkObjectIds == null || networkObjectIds.Length == 0) return;

        ulong sender = rpcParams.Receive.SenderClientId;

        for (int i = 0; i < networkObjectIds.Length; i++)
        {
            ulong id = networkObjectIds[i];
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject obj) &&
                obj != null && obj.IsSpawned)
            {
                obj.ChangeOwnership(sender);
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void ReturnOwnershipForManyToServerServerRpc(ulong[] networkObjectIds)
    {
        if (networkObjectIds == null || networkObjectIds.Length == 0) return;

        for (int i = 0; i < networkObjectIds.Length; i++)
        {
            ulong id = networkObjectIds[i];
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject obj) &&
                obj != null && obj.IsSpawned)
            {
                obj.ChangeOwnership(NetworkManager.ServerClientId);
            }
        }
    }
}


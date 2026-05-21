using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class NetworkedGrab_Compound : NetworkBehaviour
{
    [SerializeField] private bool returnOwnershipToServerOnRelease = true;

    [Tooltip("Other NetworkObjects that must change ownership together (e.g., fixed-joint cube inside the box).")]
    [SerializeField] private NetworkObject[] linkedNetworkObjects;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private NetworkObject netObj;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();
    }

    public override void OnNetworkSpawn() => ApplyPhysicsState();
    public override void OnGainedOwnership() => ApplyPhysicsState();
    public override void OnLostOwnership() => ApplyPhysicsState();

    private void OnEnable()
    {
        grab.selectEntered.AddListener(OnGrab);
        grab.selectExited.AddListener(OnRelease);
    }

    private void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnGrab);
        grab.selectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        // ✅ LOCAL logging with reliable handedness
        string hand = GetHandLabel(args);
        LocalExperimentEventLogger.Instance?.LogGrab(gameObject, hand, netObj);

        if (!IsClient || netObj == null || !netObj.IsSpawned)
            return;

        if (IsOwner)
        {
            ApplyPhysicsState();
            return;
        }

        ulong[] ids = BuildIdList(includeSelf: true);
        RequestOwnershipForManyServerRpc(ids);
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        ApplyPhysicsState();

        if (!returnOwnershipToServerOnRelease) return;
        if (!IsClient || netObj == null || !netObj.IsSpawned) return;
        if (!IsOwner) return;

        ulong[] ids = BuildIdList(includeSelf: true);
        ReturnOwnershipForManyToServerServerRpc(ids);
    }

    private void ApplyPhysicsState()
    {
        bool shouldSimulate = IsOwner || IsServer;
        rb.isKinematic = !shouldSimulate;
        rb.useGravity = shouldSimulate;
    }

    private ulong[] BuildIdList(bool includeSelf)
    {
        List<ulong> ids = new List<ulong>(8);

        if (includeSelf && netObj != null && netObj.IsSpawned)
            ids.Add(netObj.NetworkObjectId);

        if (linkedNetworkObjects != null)
        {
            foreach (var n in linkedNetworkObjects)
            {
                if (n != null && n.IsSpawned)
                    ids.Add(n.NetworkObjectId);
            }
        }

        return ids.ToArray();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestOwnershipForManyServerRpc(ulong[] networkObjectIds, ServerRpcParams rpcParams = default)
    {
        ulong sender = rpcParams.Receive.SenderClientId;

        foreach (ulong id in networkObjectIds)
        {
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
        foreach (ulong id in networkObjectIds)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject obj) &&
                obj != null && obj.IsSpawned)
            {
                obj.ChangeOwnership(NetworkManager.ServerClientId);
            }
        }
    }

    private static string GetHandLabel(SelectEnterEventArgs args)
    {
        if (args == null || args.interactorObject == null)
            return "Unknown";

        Transform t = args.interactorObject.transform;

        var handedness = t.GetComponentInParent<InteractorHandedness>();
        if (handedness != null)
            return handedness.handedness == InteractorHandedness.Hand.Left ? "Left" : "Right";

        Transform scan = t;
        for (int i = 0; i < 8 && scan != null; i++)
        {
            string n = scan.name.ToLowerInvariant();
            if (n.Contains("left")) return "Left";
            if (n.Contains("right")) return "Right";
            scan = scan.parent;
        }

        return "Unknown";
    }
}

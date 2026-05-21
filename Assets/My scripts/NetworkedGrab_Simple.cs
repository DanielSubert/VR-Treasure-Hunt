using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class NetworkedGrab_Simple : NetworkBehaviour
{
    [SerializeField] private bool returnOwnershipToServerOnRelease = true;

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

        RequestOwnershipServerRpc();
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        ApplyPhysicsState();

        if (!returnOwnershipToServerOnRelease) return;
        if (!IsClient || netObj == null || !netObj.IsSpawned) return;
        if (!IsOwner) return;

        ReturnOwnershipToServerServerRpc();
    }

    private void ApplyPhysicsState()
    {
        bool shouldSimulate = IsOwner || IsServer;
        rb.isKinematic = !shouldSimulate;
        rb.useGravity = shouldSimulate;
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestOwnershipServerRpc(ServerRpcParams rpcParams = default)
    {
        if (netObj == null || !netObj.IsSpawned) return;
        netObj.ChangeOwnership(rpcParams.Receive.SenderClientId);
    }

    [ServerRpc(RequireOwnership = false)]
    private void ReturnOwnershipToServerServerRpc()
    {
        if (netObj == null || !netObj.IsSpawned) return;
        netObj.ChangeOwnership(NetworkManager.ServerClientId);
    }

    /// <summary>
    /// Prefer explicit InteractorHandedness component (best, stable).
    /// Fallback: look for "left/right" in names up the hierarchy.
    /// </summary>
    private static string GetHandLabel(SelectEnterEventArgs args)
    {
        if (args == null || args.interactorObject == null)
            return "Unknown";

        Transform t = args.interactorObject.transform;

        // 1) Best: explicit handedness component on interactor or parents
        var handedness = t.GetComponentInParent<InteractorHandedness>();
        if (handedness != null)
            return handedness.handedness == InteractorHandedness.Hand.Left ? "Left" : "Right";

        // 2) Fallback: name-based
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

using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class NetworkedGrab_Pillow : NetworkBehaviour
{
    [Header("Attach State")]
    [Tooltip("The CHAIR ROOT that has a NetworkObject (must be a NetworkObject parent).")]
    [SerializeField] private Transform chairNetworkRoot;

    [Tooltip("A socket Transform under the chair (can be non-network). Used only for positioning.")]
    [SerializeField] private Transform chairSocket;

    [Tooltip("If true, pillow starts attached/kinematic.")]
    [SerializeField] private bool startAttached = true;

    [Header("Networking Components To Disable While Attached")]
    [SerializeField] private Behaviour clientNetworkTransformToDisable;
    [SerializeField] private Behaviour networkRigidbodyToDisable;

    [Header("Collision (Recommended)")]
    [SerializeField] private Transform chairRootForCollisionIgnore;

    [Header("Ownership")]
    [SerializeField] private bool returnOwnershipToServerOnRelease = true;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private NetworkObject netObj;

    private bool isAttached;
    private bool didInitialAttach;
    private Collider[] pillowColliders;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();
        pillowColliders = GetComponentsInChildren<Collider>(true);
    }

    private void Start()
    {
        if (startAttached)
            StartCoroutine(AttachWhenReady());
    }

    public override void OnNetworkSpawn()
    {
        if (startAttached)
            StartCoroutine(AttachWhenReady());
        else
            DetachAndEnablePhysics();
    }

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

    private IEnumerator AttachWhenReady()
    {
        if (didInitialAttach) yield break;
        if (!startAttached) yield break;

        while (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            yield return null;

        while (netObj == null || !netObj.IsSpawned)
            yield return null;

        if (didInitialAttach) yield break;

        didInitialAttach = true;
        Attach();

        Debug.Log($"{name}: Attach attempted. Parent now: {transform.parent?.name}");
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        if (!IsClient || netObj == null || !netObj.IsSpawned) return;

        if (!IsOwner)
            RequestOwnershipServerRpc();

        if (isAttached)
            DetachAndEnablePhysics();
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        ApplyPhysicsAsFreeObject();

        if (!returnOwnershipToServerOnRelease) return;
        if (!IsClient || netObj == null || !netObj.IsSpawned) return;
        if (!IsOwner) return;

        ReturnOwnershipToServerServerRpc();
    }

    private void Attach()
    {
        isAttached = true;

        SetNetWritersEnabled(false);
        IgnoreChairCollisions(true);

        if (chairNetworkRoot == null)
        {
            Debug.LogError($"{name}: chairNetworkRoot NOT assigned. Must be the chair object that has NetworkObject.");
            return;
        }

        // Validate that chairNetworkRoot really is a NetworkObject
        if (chairNetworkRoot.GetComponent<NetworkObject>() == null)
        {
            Debug.LogError($"{name}: chairNetworkRoot has no NetworkObject component. Cannot network-parent under it.");
            return;
        }

        // ✅ Network parenting allowed: NetworkObject under NetworkObject
        transform.SetParent(chairNetworkRoot, worldPositionStays: true);

        // Now place the pillow at the socket pose (relative to chair root)
        if (chairSocket != null)
        {
            // Convert socket WORLD pose into chairRoot LOCAL pose
            transform.localPosition = chairNetworkRoot.InverseTransformPoint(chairSocket.position);
            transform.localRotation = Quaternion.Inverse(chairNetworkRoot.rotation) * chairSocket.rotation;
        }
        else
        {
            Debug.LogWarning($"{name}: chairSocket not assigned; pillow attached to chair root without positioning.");
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        // Attached state: kinematic, no gravity
        rb.constraints = RigidbodyConstraints.None;
        rb.isKinematic = true;
        rb.useGravity = false;

        // Don't set velocity on kinematic bodies (avoids warnings)
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    private void DetachAndEnablePhysics()
    {
        isAttached = false;

        IgnoreChairCollisions(false);

        if (transform.parent == chairNetworkRoot)
            transform.SetParent(null, worldPositionStays: true);

        SetNetWritersEnabled(true);
        ApplyPhysicsAsFreeObject();
    }

    private void ApplyPhysicsAsFreeObject()
    {
        bool shouldSimulate = IsOwner || IsServer;
        rb.constraints = RigidbodyConstraints.None;
        rb.isKinematic = !shouldSimulate;
        rb.useGravity = shouldSimulate;
    }

    private void SetNetWritersEnabled(bool enabled)
    {
        if (clientNetworkTransformToDisable != null)
            clientNetworkTransformToDisable.enabled = enabled;

        if (networkRigidbodyToDisable != null)
            networkRigidbodyToDisable.enabled = enabled;
    }

    private void IgnoreChairCollisions(bool ignore)
    {
        if (chairRootForCollisionIgnore == null) return;

        var chairColliders = chairRootForCollisionIgnore.GetComponentsInChildren<Collider>(true);
        foreach (var pc in pillowColliders)
        {
            if (pc == null) continue;
            foreach (var cc in chairColliders)
            {
                if (cc == null) continue;
                Physics.IgnoreCollision(pc, cc, ignore);
            }
        }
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
}


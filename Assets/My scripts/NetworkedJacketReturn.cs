using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class NetworkedJacketReturn : NetworkBehaviour
{
    [Header("Snap Target")]
    [SerializeField] private Transform returnAnchor;

    [Header("Startup")]
    [SerializeField] private bool snapAndHangOnSpawn = true;

    [Header("Networking Components (Jacket)")]
    [Tooltip("Assign the jacket's ClientNetworkTransform here.")]
    [SerializeField] private Behaviour clientNetworkTransformToDisable;

    [Tooltip("Assign the jacket's NetworkRigidbody here.")]
    [SerializeField] private Behaviour networkRigidbodyToDisable;

    [Header("Ignore Collisions While Held (optional)")]
    [SerializeField] private Transform hangerRootForCollisionIgnore;
    private Collider[] jacketColliders;
    private Collider[] hangerColliders;

    [Header("Attached Cube (optional but recommended)")]
    [SerializeField] private Rigidbody attachedCubeRigidbody;

    [Tooltip("If your cube still uses a FixedJoint, assign it. If you removed joints and use parenting, leave this null.")]
    [SerializeField] private FixedJoint attachedCubeFixedJoint;

    [Tooltip("If the cube has its own ClientNetworkTransform, assign it so we can disable while attached/held.")]
    [SerializeField] private Behaviour cubeClientNetworkTransform;

    [Tooltip("If the cube has its own NetworkRigidbody, assign it so we can disable while attached/held.")]
    [SerializeField] private Behaviour cubeNetworkRigidbody;

    // Set by HangerSnapZone
    private bool isInsideHangerZone;

    // Our state
    private bool isHanging;
    private bool isHeld;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private NetworkObject netObj;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        netObj = GetComponent<NetworkObject>();
        jacketColliders = GetComponentsInChildren<Collider>(true);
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

    /// <summary>Called by HangerSnapZone.</summary>
    public void SetInsideHangerZone(bool inside) => isInsideHangerZone = inside;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        if (!snapAndHangOnSpawn) return;
        if (returnAnchor == null) return;

        StartCoroutine(SnapAndHangAfterSpawn());
    }

    private IEnumerator SnapAndHangAfterSpawn()
    {
        yield return null;
        yield return new WaitForFixedUpdate();
        SnapAndHangServer();
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        isHeld = true;

        // Leaving hanging mode (but keep stable held state)
        ExitHangingModeLocal();

        // Stop residual motion
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // While held: stop NGO writers from "correcting" the transform
        SetJacketNetWritersEnabled(false);

        // While held: XR Kinematic grabbing is happiest if RB is kinematic
        rb.isKinematic = true;
        rb.useGravity = false;

        // Optional: ignore solid hanger collisions (never ignore triggers)
        IgnoreHangerCollisions(true);

        // Keep attached cube stable while jacket is held
        SetAttachedCubeAttachedState(true);
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        isHeld = false;

        IgnoreHangerCollisions(false);

        bool willSnap = isInsideHangerZone && returnAnchor != null && netObj != null && netObj.IsSpawned;

        // If we are snapping, server will put us back into hanging mode (writers disabled).
        if (willSnap)
        {
            // Keep held/attached stability until snap happens
            SnapAndHangServerRpc();
            return;
        }

        // Otherwise: free object again
        rb.isKinematic = false;
        rb.useGravity = true;

        // Re-enable NGO writers so other clients see motion after release
        SetJacketNetWritersEnabled(true);

        // Allow cube to behave normally again if it's not attached
        SetAttachedCubeAttachedState(false);
    }

    [ServerRpc(RequireOwnership = false)]
    private void SnapAndHangServerRpc()
    {
        SnapAndHangServer();
    }

    private void SnapAndHangServer()
    {
        if (!IsServer) return;
        if (returnAnchor == null) return;
        if (netObj == null || !netObj.IsSpawned) return;

        // Server owns while hanging
        netObj.ChangeOwnership(NetworkManager.ServerClientId);

        // Snap
        transform.SetPositionAndRotation(returnAnchor.position, returnAnchor.rotation);

        // Stop motion
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        EnterHangingModeLocal();
    }

    private void EnterHangingModeLocal()
    {
        isHanging = true;

        // Lock jacket in place while hanging
        rb.isKinematic = true;
        rb.useGravity = false;

        // Disable NGO writers while hanging (prevents drift/corrections)
        SetJacketNetWritersEnabled(false);

        // Keep cube stable while hanging
        SetAttachedCubeAttachedState(true);
    }

    private void ExitHangingModeLocal()
    {
        if (!isHanging) return;
        isHanging = false;

        // Do NOT re-enable writers here; OnGrab/OnRelease decide the correct state.
    }

    private void SetJacketNetWritersEnabled(bool enabled)
    {
        if (clientNetworkTransformToDisable != null)
            clientNetworkTransformToDisable.enabled = enabled;

        if (networkRigidbodyToDisable != null)
            networkRigidbodyToDisable.enabled = enabled;
    }

    private void SetAttachedCubeAttachedState(bool attached)
    {
        if (attachedCubeRigidbody == null) return;

        // Only treat as "attached" if joint exists OR cube is still parented under jacket
        bool actuallyAttached = (attachedCubeFixedJoint != null) || attachedCubeRigidbody.transform.IsChildOf(transform);

        if (!actuallyAttached)
        {
            // If cube is not attached, ensure we don't keep it frozen
            if (!attached)
            {
                if (cubeClientNetworkTransform != null) cubeClientNetworkTransform.enabled = true;
                if (cubeNetworkRigidbody != null) cubeNetworkRigidbody.enabled = true;
                attachedCubeRigidbody.isKinematic = false;
                attachedCubeRigidbody.useGravity = true;
            }
            return;
        }

        if (attached)
        {
            // Freeze cube while attached/held/hanging
            if (cubeClientNetworkTransform != null) cubeClientNetworkTransform.enabled = false;
            if (cubeNetworkRigidbody != null) cubeNetworkRigidbody.enabled = false;

            attachedCubeRigidbody.velocity = Vector3.zero;
            attachedCubeRigidbody.angularVelocity = Vector3.zero;
            attachedCubeRigidbody.isKinematic = true;
            attachedCubeRigidbody.useGravity = false;
        }
        else
        {
            // When jacket released in world, cube can resume normal behavior (still attached via parenting/joint if present)
            if (cubeClientNetworkTransform != null) cubeClientNetworkTransform.enabled = true;
            if (cubeNetworkRigidbody != null) cubeNetworkRigidbody.enabled = true;

            attachedCubeRigidbody.isKinematic = false;
            attachedCubeRigidbody.useGravity = true;
        }
    }

    private void IgnoreHangerCollisions(bool ignore)
    {
        if (hangerRootForCollisionIgnore == null) return;

        hangerColliders = hangerRootForCollisionIgnore.GetComponentsInChildren<Collider>(true);

        foreach (var jc in jacketColliders)
        {
            if (jc == null) continue;
            foreach (var hc in hangerColliders)
            {
                if (hc == null) continue;
                if (hc.isTrigger) continue; // never ignore trigger colliders
                Physics.IgnoreCollision(jc, hc, ignore);
            }
        }
    }
}


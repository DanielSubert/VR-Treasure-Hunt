using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class FixedJointAnchorUntilGrab : NetworkBehaviour
{
    [Header("Anchor (Hanger)")]
    [Tooltip("The locked hanger rigidbody the cube is fixed to.")]
    [SerializeField] private Rigidbody hangerRigidbody;

    [Header("While Attached")]
    [Tooltip("While the cube has a FixedJoint, keep it parked (no gravity, kinematic).")]
    [SerializeField] private bool parkWhileAttached = true;

    [Header("Components to enable after detaching")]
    [Tooltip("Optional: If you disable these while attached to prevent network/physics fighting, assign them here.")]
    [SerializeField] private Behaviour[] enableAfterDetach;

    private Rigidbody rb;
    private XRGrabInteractable grab;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grab = GetComponent<XRGrabInteractable>();
    }

    public override void OnNetworkSpawn()
    {
        // Server should be the authority that ensures the joint exists at the start.
        // In offline (not listening) this will still work via Start().
        if (IsServer)
            EnsureJointExists_Server();

        ApplyAttachedState_Local();
    }

    private void Start()
    {
        // Offline/local mode support
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
        {
            EnsureJointExists_Offline();
            ApplyAttachedState_Local();
        }
    }

    private void OnEnable()
    {
        if (grab != null)
            grab.selectEntered.AddListener(OnGrabbed);
    }

    private void OnDisable()
    {
        if (grab != null)
            grab.selectEntered.RemoveListener(OnGrabbed);
    }

    private void Update()
    {
        // Keep state consistent if something destroys/creates the joint.
        ApplyAttachedState_Local();
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        // DetachCubeOnGrab already destroys the FixedJoint (network-safe).
        // We just ensure that after detaching, physics/network components are enabled.

        // If we are offline, just apply local state on next frame.
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return;

        // In multiplayer, ask server to force-enable after detach for everyone.
        if (IsClient)
            EnableAfterDetachServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void EnableAfterDetachServerRpc()
    {
        // Server applies local changes first
        ForceEnableAfterDetach_Local();

        // Then all clients apply same enabling (because enabled/disabled flags are not networked)
        EnableAfterDetachClientRpc();
    }

    [ClientRpc]
    private void EnableAfterDetachClientRpc()
    {
        ForceEnableAfterDetach_Local();
    }

    private void ForceEnableAfterDetach_Local()
    {
        // If joint is still present, don’t force-enable yet.
        if (GetComponent<FixedJoint>() != null)
            return;

        // Let the cube behave like a normal physics object now
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.WakeUp();

        // Enable any networking/grab helper scripts if you chose to disable them while attached
        if (enableAfterDetach != null)
        {
            for (int i = 0; i < enableAfterDetach.Length; i++)
            {
                if (enableAfterDetach[i] != null)
                    enableAfterDetach[i].enabled = true;
            }
        }
    }

    private void ApplyAttachedState_Local()
    {
        var joint = GetComponent<FixedJoint>();
        bool attached = (joint != null);

        if (parkWhileAttached && attached)
        {
            // Keep it perfectly parked under the hat until detached
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;

            // Optional: If you want ZERO chance of network transform fighting while parked,
            // you can disable specific scripts/components manually and re-enable them on detach.
            // (Only do this if you actually see issues.)
            if (enableAfterDetach != null)
            {
                for (int i = 0; i < enableAfterDetach.Length; i++)
                {
                    if (enableAfterDetach[i] != null)
                        enableAfterDetach[i].enabled = false;
                }
            }
        }
        else if (!attached)
        {
            // Joint gone -> ensure it becomes a normal object
            // (NetworkedGrab_Simple will also manage kinematic/gravity depending on ownership;
            // this just ensures it isn't stuck parked.)
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }

    private void EnsureJointExists_Server()
    {
        if (hangerRigidbody == null)
        {
            Debug.LogError($"[{nameof(FixedJointAnchorUntilGrab)}] No hangerRigidbody assigned on {name}.");
            return;
        }

        // Only add if it doesn't exist already
        var joint = GetComponent<FixedJoint>();
        if (joint == null)
        {
            joint = gameObject.AddComponent<FixedJoint>();
            joint.connectedBody = hangerRigidbody;
            joint.enableCollision = false;
            joint.breakForce = Mathf.Infinity;
            joint.breakTorque = Mathf.Infinity;
        }
        else
        {
            joint.connectedBody = hangerRigidbody;
        }
    }

    private void EnsureJointExists_Offline()
    {
        if (hangerRigidbody == null) return;

        var joint = GetComponent<FixedJoint>();
        if (joint == null)
        {
            joint = gameObject.AddComponent<FixedJoint>();
            joint.connectedBody = hangerRigidbody;
            joint.enableCollision = false;
            joint.breakForce = Mathf.Infinity;
            joint.breakTorque = Mathf.Infinity;
        }
        else
        {
            joint.connectedBody = hangerRigidbody;
        }
    }
}

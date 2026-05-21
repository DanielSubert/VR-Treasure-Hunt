using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class AttachableProp : MonoBehaviour
{
    [Header("Attach State")]
    [SerializeField] private bool startAttached = true;
    [SerializeField] private Transform socket;

    [Tooltip("Offset relative to the socket (local space). Usually small +Y to avoid clipping.")]
    [SerializeField] private Vector3 localPositionOffset = Vector3.zero;

    [Tooltip("Rotation offset relative to the socket (local space). Usually zero.")]
    [SerializeField] private Vector3 localEulerOffset = Vector3.zero;

    [Header("Attached Behavior")]
    [SerializeField] private bool kinematicWhileAttached = true;

    [Tooltip("Continuously forces the prop to match the socket every frame while attached.")]
    [SerializeField] private bool hardLockWhileAttached = true;

    [Header("Disable Transform Drivers While Attached (IMPORTANT)")]
    [Tooltip("Add ClientNetworkTransform + NetworkRigidbody here on the pillow.")]
    [SerializeField] private Behaviour[] disableWhileAttached;

    [Header("Visibility (Optional)")]
    [Tooltip("If something is disabling renderers at runtime, this forces them ON while attached/detached.")]
    [SerializeField] private bool forceRenderersEnabled = false;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private Renderer[] renderers;

    private bool isAttached;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        renderers = GetComponentsInChildren<Renderer>(includeInactive: true);

        grab.selectEntered.AddListener(OnGrabbed);
    }

    private void Start()
    {
        if (startAttached && socket != null)
            AttachToSocket(socket);
        else
            DetachFromSocket();
    }

    private void OnDestroy()
    {
        if (grab != null)
            grab.selectEntered.RemoveListener(OnGrabbed);
    }

    private void LateUpdate()
    {
        if (!isAttached || !hardLockWhileAttached || socket == null)
            return;

        // Keep perfect alignment
        transform.localPosition = localPositionOffset;
        transform.localRotation = Quaternion.Euler(localEulerOffset);

        // Stop any physics drift
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            if (kinematicWhileAttached)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        if (forceRenderersEnabled)
            SetRenderersEnabled(true);
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        // On grab, detach immediately so Velocity Tracking works normally
        if (isAttached)
            DetachFromSocket();
    }

    public void AttachToSocket(Transform newSocket)
    {
        socket = newSocket;
        isAttached = true;

        // CRITICAL: stop network components from overwriting the transform
        SetDriversEnabled(false);

        transform.SetParent(socket, worldPositionStays: false);
        transform.localPosition = localPositionOffset;
        transform.localRotation = Quaternion.Euler(localEulerOffset);

        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            if (kinematicWhileAttached)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        if (forceRenderersEnabled)
            SetRenderersEnabled(true);
    }

    public void DetachFromSocket()
    {
        isAttached = false;

        // Unparent in world space so it stays where it is
        transform.SetParent(null, worldPositionStays: true);

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        // Re-enable network syncing once it's a free object
        SetDriversEnabled(true);

        if (forceRenderersEnabled)
            SetRenderersEnabled(true);
    }

    private void SetDriversEnabled(bool enabled)
    {
        if (disableWhileAttached == null) return;

        for (int i = 0; i < disableWhileAttached.Length; i++)
        {
            if (disableWhileAttached[i] != null)
                disableWhileAttached[i].enabled = enabled;
        }
    }

    private void SetRenderersEnabled(bool enabled)
    {
        if (renderers == null) return;

        foreach (var r in renderers)
            if (r != null) r.enabled = enabled;
    }
}


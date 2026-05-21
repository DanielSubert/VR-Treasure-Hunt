using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class DetachOnGrab : MonoBehaviour
{
    [SerializeField] private Behaviour cubeClientNetworkTransform;
    [SerializeField] private Behaviour cubeNetworkRigidbody;

    private XRGrabInteractable grab;
    private Rigidbody rb;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        grab.selectEntered.AddListener(OnGrab);
    }

    private void OnDestroy()
    {
        if (grab != null) grab.selectEntered.RemoveListener(OnGrab);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        // Detach from jacket
        transform.SetParent(null, worldPositionStays: true);

        // Re-enable networking writers now that it's a free object
        if (cubeClientNetworkTransform != null) cubeClientNetworkTransform.enabled = true;
        if (cubeNetworkRigidbody != null) cubeNetworkRigidbody.enabled = true;

        // Free physics locally (your grab scripts may override as needed)
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}



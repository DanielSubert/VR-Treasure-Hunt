using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class DetachablePillow : MonoBehaviour
{
    private Transform originalParent;
    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;

    void Awake()
    {
        originalParent = transform.parent;
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();

        grabInteractable.selectEntered.AddListener(OnGrabbed);
        grabInteractable.selectExited.AddListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        // Detach from the chair
        transform.parent = null;
        rb.isKinematic = false; // Ensure it's fully physics-enabled
    }

    void OnReleased(SelectExitEventArgs args)
    {
        // Do nothing for now — pillow stays detached
        // Optional: reattach to the chair if placed back on it
    }
}

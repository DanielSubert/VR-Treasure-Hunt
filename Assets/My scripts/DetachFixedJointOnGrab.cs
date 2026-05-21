using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class DetachFixedJointOnGrab : MonoBehaviour
{
    private XRGrabInteractable grab;
    private FixedJoint joint;
    private Rigidbody rb;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        joint = GetComponent<FixedJoint>();

        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);
    }

    void Start()
    {
        LockToChair();
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        UnlockFromChair();
        if (joint != null)
        {
            Destroy(joint);
        }
    }

    void OnReleased(SelectExitEventArgs args)
    {
        // Cancel throw velocity entirely
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        // Ensure gravity and full movement
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;
    }

    void LockToChair()
    {
        if (rb != null)
        {
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY |
                             RigidbodyConstraints.FreezePositionX |
                             RigidbodyConstraints.FreezeRotation;
        }
    }

    void UnlockFromChair()
    {
        if (rb != null)
        {
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
        }
    }
}



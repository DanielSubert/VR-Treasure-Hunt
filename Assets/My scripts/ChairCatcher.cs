using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ChairCatcher : MonoBehaviour
{
    private HashSet<XRGrabInteractable> trackedObjects = new HashSet<XRGrabInteractable>();

    private void OnCollisionEnter(Collision collision)
    {
        Rigidbody rb = collision.rigidbody;

        if (rb != null && !rb.isKinematic)
        {
            // Freeze motion
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;

            // Register grab listener
            XRGrabInteractable grab = collision.gameObject.GetComponent<XRGrabInteractable>();
            if (grab != null && !trackedObjects.Contains(grab))
            {
                grab.selectEntered.AddListener(OnObjectGrabbed);
                trackedObjects.Add(grab);
            }
        }
    }

    private void OnObjectGrabbed(SelectEnterEventArgs args)
    {
        Rigidbody rb = args.interactableObject.transform.GetComponent<Rigidbody>();

        if (rb != null)
        {
            // Unfreeze and reset motion
            rb.constraints = RigidbodyConstraints.None;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Force gravity back on in next frame
            StartCoroutine(EnableGravityDelayed(rb));
        }
    }

    private IEnumerator EnableGravityDelayed(Rigidbody rb)
    {
        yield return null; // Wait 1 frame
        rb.useGravity = true;
    }
}


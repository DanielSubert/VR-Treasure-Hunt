using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class JacketBehavior : NetworkBehaviour
{
    public Transform hangerPosition; // Assign in Inspector
    public GameObject hiddenCube;    // Assign in Inspector
    public float revealAngle = 60f;  // Angle threshold to reveal cube

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private bool isGrabbed = false;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();

        grabInteractable.selectEntered.AddListener(OnGrab);
        grabInteractable.selectExited.AddListener(OnRelease);
    }

    private new void OnDestroy()
    {
        grabInteractable.selectEntered.RemoveListener(OnGrab);
        grabInteractable.selectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        isGrabbed = true;
        rb.isKinematic = false;
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        isGrabbed = false;
        rb.isKinematic = true;

        // Tell server to reset position
        ResetPositionServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void ResetPositionServerRpc()
    {
        transform.SetPositionAndRotation(hangerPosition.position, hangerPosition.rotation);
    }


    private void Update()
    {
        if (!isGrabbed || hiddenCube == null || hiddenCube.activeSelf)
            return;

        float angle = Vector3.Angle(transform.forward, Vector3.forward); // Adjust this based on your orientation

        if (angle > revealAngle)
        {
            hiddenCube.SetActive(true); // Reveal the cube when jacket is rotated enough
        }
    }
}

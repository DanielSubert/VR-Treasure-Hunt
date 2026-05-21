using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class DetachCubeOnGrab : NetworkBehaviour
{
    private XRGrabInteractable grab;

    [Header("Debug")]
    [SerializeField] private bool logDetach = true;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        if (grab == null)
        {
            Debug.LogError($"[{nameof(DetachCubeOnGrab)}] Missing XRGrabInteractable on {name}");
            enabled = false;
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

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        // ✅ Always detach immediately on the grabbing machine
        DetachLocal();

        // If not connected to NGO, done.
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return;

        // If the object isn't spawned, RPCs won't work (and your BasketTrigger won't score it either).
        if (!IsSpawned)
        {
            if (logDetach) Debug.LogWarning($"[{nameof(DetachCubeOnGrab)}] {name} grabbed but NetworkObject IsSpawned == false.");
            return;
        }

        // Tell server so all peers detach as well
        DetachServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void DetachServerRpc()
    {
        DetachLocal();
        DetachClientRpc();
    }

    [ClientRpc]
    private void DetachClientRpc()
    {
        DetachLocal();
    }

    private void DetachLocal()
    {
        var joints = GetComponents<FixedJoint>();
        if (logDetach) Debug.Log($"[{nameof(DetachCubeOnGrab)}] {name}: destroying {joints.Length} FixedJoint(s).");

        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i] != null)
                Destroy(joints[i]);
        }
    }
}


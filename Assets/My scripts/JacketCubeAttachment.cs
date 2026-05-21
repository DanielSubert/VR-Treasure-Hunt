using System.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
public class JacketCubeAttachment : NetworkBehaviour
{
    [Header("References")]
    [Tooltip("The cube NetworkObject that starts attached to the jacket.")]
    [SerializeField] private NetworkObject cubeNetworkObject;

    [Tooltip("A child Transform on the jacket used as the cube's resting pose (can be non-network).")]
    [SerializeField] private Transform cubeSocket;

    [Tooltip("If true, attach the cube on spawn (server authoritative).")]
    [SerializeField] private bool attachOnSpawn = true;

    private NetworkObject jacketNetObj;

    [Header("Cube net writers to disable while attached")]
    [SerializeField] private Behaviour cubeClientNetworkTransform;
    [SerializeField] private Behaviour cubeNetworkRigidbody;

    private void Awake()
    {
        jacketNetObj = GetComponent<NetworkObject>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        if (!attachOnSpawn) return;

        // Delay a moment so scene objects are spawned and stable.
        StartCoroutine(AttachAfterSpawn());
    }

    private IEnumerator AttachAfterSpawn()
    {
        yield return null;
        yield return new WaitForFixedUpdate();
        TryAttachCubeServer();
    }




    /// <summary>
    /// Call this from other scripts too if you ever want to re-attach the cube.
    /// </summary>
    public void TryAttachCubeServer()
    {
        if (!IsServer) return;
        if (cubeNetworkObject == null || !cubeNetworkObject.IsSpawned) return;
        if (cubeSocket == null) return;

        // Network-parent under jacket NO
        cubeNetworkObject.TrySetParent(jacketNetObj, worldPositionStays: true);

        Transform cubeT = cubeNetworkObject.transform;
        Transform jacketT = jacketNetObj.transform;

        // Snap LOCAL pose from socket WORLD pose (your working version)
        cubeT.localPosition = jacketT.InverseTransformPoint(cubeSocket.position);
        cubeT.localRotation = Quaternion.Inverse(jacketT.rotation) * cubeSocket.rotation;

        // Freeze physics while attached
        var rb = cubeT.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // ✅ IMPORTANT: disable cube writers while attached so it only follows jacket parenting
        if (cubeClientNetworkTransform != null) cubeClientNetworkTransform.enabled = false;
        if (cubeNetworkRigidbody != null) cubeNetworkRigidbody.enabled = false;
    }
}
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class JacketCubeSpawnSnap : NetworkBehaviour
{
    [SerializeField] private NetworkObject cubeNetObj;
    [SerializeField] private Transform cubeSocket;

    private NetworkObject jacketNetObj;

    private void Awake()
    {
        jacketNetObj = GetComponent<NetworkObject>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        if (cubeNetObj == null || cubeSocket == null) return;

        StartCoroutine(SnapAfterSpawn());
    }

    private IEnumerator SnapAfterSpawn()
    {
        // Wait for other scripts (ClientNetworkTransform/NetworkRigidbody/etc.)
        yield return null;
        yield return new WaitForFixedUpdate(); // after physics resolves

        if (cubeNetObj == null || !cubeNetObj.IsSpawned) yield break;

        // 1) Ensure the cube is parented under the jacket NetworkObject (network-safe)
        cubeNetObj.TrySetParent(jacketNetObj, worldPositionStays: true);

        // 2) Snap cube EXACTLY to the socket in world space
        cubeNetObj.transform.SetPositionAndRotation(cubeSocket.position, cubeSocket.rotation);

        // 3) Freeze cube while attached so physics can’t “push it out”
        var rb = cubeNetObj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }
}


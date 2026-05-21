using Unity.Netcode;
using UnityEngine;

public class NetworkPouchEnabler : NetworkBehaviour
{
    [SerializeField] private GameObject pouchRoot;

    public override void OnNetworkSpawn()
    {
        // If not assigned, assume this object is the pouch root
        if (pouchRoot == null)
            pouchRoot = gameObject;

        // Always enable when the network object spawns
        pouchRoot.SetActive(true);
    }
}


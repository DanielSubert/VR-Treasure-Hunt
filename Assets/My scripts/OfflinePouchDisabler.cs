using Unity.Netcode;
using UnityEngine;

public class OfflinePouchDisabler : MonoBehaviour
{
    [SerializeField] private GameObject offlinePouchRoot;

    private bool disabledOnce;

    private void Update()
    {
        if (disabledOnce) return;

        // Disable offline pouch once we are actually connected as a client
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && NetworkManager.Singleton.IsConnectedClient)
        {
            if (offlinePouchRoot != null)
            {
                offlinePouchRoot.SetActive(false);
                Debug.Log("[OfflinePouchDisabler] Disabled offline coinpouch/UI after connecting.");
            }
            else
            {
                Debug.LogWarning("[OfflinePouchDisabler] offlinePouchRoot not assigned.");
            }

            disabledOnce = true;
        }
    }
}

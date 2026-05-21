using Unity.Netcode;
using UnityEngine;

public class PouchModeSwitcher : MonoBehaviour
{
    public enum PouchMode
    {
        OfflineTutorialPouch,
        NetworkMultiplayerPouch
    }

    [SerializeField] private PouchMode mode = PouchMode.OfflineTutorialPouch;

    [Tooltip("If assigned, this object will be enabled/disabled. If null, this GameObject is used.")]
    [SerializeField] private GameObject targetRoot;

    private bool lastConnected;

    private void Awake()
    {
        if (targetRoot == null)
            targetRoot = gameObject;

        Apply();
    }

    private void Update()
    {
        bool connected = NetworkManager.Singleton != null &&
                         NetworkManager.Singleton.IsClient &&
                         NetworkManager.Singleton.IsConnectedClient;

        if (connected != lastConnected)
        {
            lastConnected = connected;
            Apply();
        }
    }

    private void Apply()
    {
        bool connected = NetworkManager.Singleton != null &&
                         NetworkManager.Singleton.IsClient &&
                         NetworkManager.Singleton.IsConnectedClient;

        // Offline tutorial pouch: visible when NOT connected
        // Network multiplayer pouch: visible when connected
        bool shouldBeActive = (mode == PouchMode.OfflineTutorialPouch) ? !connected : connected;

        if (targetRoot != null)
            targetRoot.SetActive(shouldBeActive);
    }
}

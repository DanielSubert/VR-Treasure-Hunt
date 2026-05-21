using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class BasketTrigger : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text scoreText;

    [Header("Tutorial")]
    [SerializeField] private int tutorialTarget = 3;

    private int tutorialScore = 0;
    private bool tutorialComplete = false;

    // If true, UI shows experiment scoreboard (instead of tutorial text)
    private bool experimentUIActive = false;

    // We cache which client this pouch belongs to (owner of nearest parent NetworkObject)
    private NetworkObject ownerNetworkObjectInParents;
    private ulong pouchOwnerClientId = ulong.MaxValue;

    private PlayerScore cachedOwnerPlayerScore;

    private void Start()
    {
        ResolvePouchOwner();
        UpdateScoreUI();
    }

    private void Update()
    {
        // If we are in multiplayer, switch UI when experiment starts
        if (!experimentUIActive &&
            ExperimentController.Instance != null &&
            ExperimentController.Instance.State.Value == ExperimentState.Running)
        {
            experimentUIActive = true;
        }

        // Keep caches fresh
        if (pouchOwnerClientId == ulong.MaxValue || ownerNetworkObjectInParents == null || !ownerNetworkObjectInParents.IsSpawned)
            ResolvePouchOwner();

        if (cachedOwnerPlayerScore == null && pouchOwnerClientId != ulong.MaxValue)
            cachedOwnerPlayerScore = FindPlayerScoreForClient(pouchOwnerClientId);

        UpdateScoreUI();
    }

    private void ResolvePouchOwner()
    {
        ownerNetworkObjectInParents = GetComponentInParent<NetworkObject>(true);

        // Case 1: pouch is under a spawned NetworkObject (network avatar pouch)
        if (ownerNetworkObjectInParents != null && ownerNetworkObjectInParents.IsSpawned)
        {
            pouchOwnerClientId = ownerNetworkObjectInParents.OwnerClientId;
            cachedOwnerPlayerScore = FindPlayerScoreForClient(pouchOwnerClientId);
            return;
        }

        // Case 2: OFFLINE pouch (no NetworkObject in parents).
        // If we are connected as a client, treat this pouch UI as belonging to the LOCAL client.
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient)
        {
            pouchOwnerClientId = NetworkManager.Singleton.LocalClientId;
            cachedOwnerPlayerScore = FindPlayerScoreForClient(pouchOwnerClientId);
            return;
        }

        // Not connected: tutorial-only
        pouchOwnerClientId = ulong.MaxValue;
        cachedOwnerPlayerScore = null;
    }

    private PlayerScore FindPlayerScoreForClient(ulong clientId)
    {
        if (clientId == ulong.MaxValue) return null;

        PlayerScore[] all = FindObjectsOfType<PlayerScore>(true);
        foreach (var ps in all)
        {
            if (ps != null && ps.IsSpawned && ps.OwnerClientId == clientId)
                return ps;
        }
        return null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other) return;
        if (!other.CompareTag("Treasure")) return;

        TreasureType treasure = other.GetComponent<TreasureType>();
        if (treasure == null) return;

        // Tutorial cubes always work
        if (treasure.kind == TreasureKind.Tutorial)
        {
            tutorialScore++;
            tutorialComplete = tutorialScore >= tutorialTarget;

            UpdateScoreUI();
            Destroy(other.gameObject);
            return;
        }

        // Experiment cubes: only score when experiment running
        if (treasure.kind != TreasureKind.Game)
            return;

        if (ExperimentController.Instance == null ||
            ExperimentController.Instance.State.Value != ExperimentState.Running)
            return;

        // Determine which client this pouch belongs to
        if (pouchOwnerClientId == ulong.MaxValue)
            ResolvePouchOwner();

        // Must have an owner score object in multiplayer
        if (cachedOwnerPlayerScore == null)
            cachedOwnerPlayerScore = FindPlayerScoreForClient(pouchOwnerClientId);

        if (cachedOwnerPlayerScore == null)
        {
            Debug.LogWarning("[BasketTrigger] Could not find PlayerScore for pouch owner.");
            return;
        }

        NetworkObject cubeNO = other.GetComponentInParent<NetworkObject>();
        if (cubeNO == null || !cubeNO.IsSpawned)
            return;

        ForceLocalReleaseIfHeld(other);

        // Log local collection timestamp (pouch is always left hand in your setup)
        LocalExperimentEventLogger.Instance?.LogCollect(cubeNO.gameObject, "Left", cubeNO);

        cachedOwnerPlayerScore.SubmitTreasureServerRpc(cubeNO.NetworkObjectId);

        experimentUIActive = true;
    }

    private void ForceLocalReleaseIfHeld(Collider other)
    {
        XRGrabInteractable grab = other.GetComponentInParent<XRGrabInteractable>();
        if (grab == null) return;

        var interactor = grab.GetOldestInteractorSelecting();
        if (interactor == null) return;

        var interactionManager = grab.interactionManager;
        if (interactionManager != null)
            interactionManager.SelectExit(interactor, grab);
    }

    private int GetOwnerScore()
    {
        return cachedOwnerPlayerScore != null ? cachedOwnerPlayerScore.Score.Value : 0;
    }

    // UPDATED: read from controller scoreboard (same source as End UI)
    private int GetOtherScoreRelativeToLocal()
    {
        if (ExperimentController.Instance == null) return 0;
        if (pouchOwnerClientId == ulong.MaxValue) return 0;

        // Host pouch -> other is guest
        if (pouchOwnerClientId == 0)
            return ExperimentController.Instance.GuestScore.Value;

        // Guest pouch -> other is host
        return ExperimentController.Instance.HostScore.Value;
    }

    private void UpdateScoreUI()
    {
        if (scoreText == null) return;

        if (!experimentUIActive)
        {
            if (!tutorialComplete)
                scoreText.text = $"Tutorial: {tutorialScore}/{tutorialTarget}";
            else
                scoreText.text = "Tutorial complete!\nYou may now connect.";
            return;
        }

        int ownerScore = GetOwnerScore();
        int otherScore = GetOtherScoreRelativeToLocal();
        scoreText.text = $"Your Score: {ownerScore}\nOther Player: {otherScore}";
    }

    public void OnExperimentDoorOpened()
    {
        experimentUIActive = true;
        UpdateScoreUI();
    }
}


using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using DoorScript;

public enum ExperimentState : byte
{
    Waiting = 0,
    Running = 1,
    Ended = 2
}

public enum ExperimentEndReason : byte
{
    TimerRanOut = 0,
    AllCubesCollected = 1,
    Manual = 2
}

public enum DoorOpenMode : byte
{
    OpenWhenTwoPlayersConnected = 0,
    OpenWhenAnyPlayerConnected = 1
}

public class ExperimentController : NetworkBehaviour
{
    public static ExperimentController Instance { get; private set; }

    [Header("Experiment Config")]
    [SerializeField] private int totalCubes = 20;      // must be <= 32 for uint bitmask
    [SerializeField] private int cubesToEnable = 10;
    [SerializeField] private float durationSeconds = 180f;

    [Header("Persistence (mask alternation)")]
    [SerializeField] private string persistenceKey = "ExperimentMask";

    [Header("End UI")]
    [SerializeField] private GameObject endUiPrefab;

    [Header("End UI Collision Avoidance")]
    [Tooltip("Which layers block/stop the End UI placement raycast.")]
    [SerializeField] private LayerMask endUiBlockerMask = ~0; // everything by default

    [Tooltip("Minimum distance from the camera (meters).")]
    [SerializeField] private float endUiMinDistance = 0.6f;

    [Header("Door to Experiment Room")]
    [SerializeField] private Door experimentDoor;
    [SerializeField] private DoorOpenMode doorOpenMode = DoorOpenMode.OpenWhenTwoPlayersConnected;

    // ===== Network Variables =====
    public NetworkVariable<ExperimentState> State = new(
        ExperimentState.Waiting,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<double> StartServerTime = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<float> Duration = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<uint> ActiveCubeMask = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<int> Seed = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<int> TotalCollected = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> DoorIsOpen = new(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    // ===== NEW: Authoritative Scoreboard (read by everyone, written by server) =====
    public NetworkVariable<int> HostScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    public NetworkVariable<int> GuestScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    // ===== Local end cache for end UI RPC =====
    private ulong hostIdCached;
    private ulong guestIdCached;
    private int hostScoreCached;
    private int guestScoreCached;
    private float remainingSecondsCached;
    private ExperimentEndReason endReasonCached;

    private GameObject spawnedEndUi;

    // ===== Randomization memory =====
    private bool lastRunWasRandom;
    private uint lastRandomMask;

    [Header("End UI (Head-Locked)")]
    [SerializeField] private float endUiHeadLockedDistance = 1.2f; // meters in front of camera
    [SerializeField] private float endUiHeadLockedVerticalOffset = -0.05f; // slight downwards offset

    private void Awake()
    {
        Instance = this;
    }

    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        DoorIsOpen.OnValueChanged -= OnDoorIsOpenChanged;

        if (NetworkManager.Singleton != null && IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        base.OnDestroy();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        DoorIsOpen.OnValueChanged += OnDoorIsOpenChanged;
        OnDoorIsOpenChanged(false, DoorIsOpen.Value);

        if (IsServer)
        {
            Duration.Value = durationSeconds;
            State.Value = ExperimentState.Waiting;
            TotalCollected.Value = 0;
            ActiveCubeMask.Value = 0;
            StartServerTime.Value = 0;

            // NEW: ensure scoreboard starts from a known value
            HostScore.Value = 0;
            GuestScore.Value = 0;

            LoadRandomizationMemory();

            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

            EvaluateDoorOpenCondition();
        }
    }

    private void Update()
    {
        if (!IsServer)
            return;

        if (State.Value == ExperimentState.Running)
        {
            double elapsed = NetworkManager.Singleton.ServerTime.Time - StartServerTime.Value;
            if (elapsed >= Duration.Value)
            {
                EndExperimentInternal(ExperimentEndReason.TimerRanOut);
            }
        }
    }

    // ===== Door logic =====
    private void OnDoorIsOpenChanged(bool previous, bool current)
    {
        if (experimentDoor == null)
            return;

        experimentDoor.SetOpen(current);
        Debug.Log($"[ExperimentController] DoorIsOpen changed {previous} -> {current} (applied locally)");
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"[ExperimentController] Client connected: {clientId} | ConnectedCount={NetworkManager.Singleton.ConnectedClientsIds.Count}");
        EvaluateDoorOpenCondition();
    }

    private void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"[ExperimentController] Client disconnected: {clientId} | ConnectedCount={NetworkManager.Singleton.ConnectedClientsIds.Count}");
    }

    private void EvaluateDoorOpenCondition()
    {
        if (!IsServer || NetworkManager.Singleton == null)
            return;

        int connected = NetworkManager.Singleton.ConnectedClientsIds.Count;

        bool shouldOpen = doorOpenMode == DoorOpenMode.OpenWhenAnyPlayerConnected
            ? (connected >= 1)
            : (connected >= 2);

        if (shouldOpen && !DoorIsOpen.Value)
        {
            DoorIsOpen.Value = true;
            Debug.Log("[ExperimentController] DoorIsOpen set TRUE by server.");
        }
    }

    // ===== Researcher-only start/reset (Editor Context Menu) =====
    [ContextMenu("Start Experiment (Editor)")]
    private void StartExperimentEditor()
    {
        if (!IsServer)
        {
            Debug.LogWarning("[ExperimentController] StartExperimentEditor called but not server.");
            return;
        }
        StartExperimentInternal();
    }

    [ContextMenu("Reset Experiment (Editor)")]
    private void ResetExperimentEditor()
    {
        if (!IsServer)
        {
            Debug.LogWarning("[ExperimentController] ResetExperimentEditor called but not server.");
            return;
        }
        ResetExperimentInternal();
    }

    private void StartExperimentInternal()
    {
        if (State.Value == ExperimentState.Running)
            return;

        int seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
        uint mask = ChooseActiveCubesMask(seed);

        Seed.Value = seed;
        ActiveCubeMask.Value = mask;
        // Log active cube IDs on server AND on all clients (so you can see it on both PCs)
        bool wasComplementRun = !lastRunWasRandom;
        // Explanation: in your logic, when you use the complement mask, you set lastRunWasRandom=false afterwards.
        // This flag is only for readable logging; if it prints inverted, tell me and we’ll flip it.

        var ids = GetActiveCubeIdsFromMask(mask, totalCubes);
        Debug.Log($"[ExperimentController] Active cube IDs (server) | Seed={seed} | IDs: {FormatCubeIdList(ids)}");
        LogActiveCubeIdsClientRpc(mask, totalCubes, seed, wasComplementRun);

        TotalCollected.Value = 0;

        Duration.Value = durationSeconds;
        StartServerTime.Value = NetworkManager.Singleton.ServerTime.Time;
        State.Value = ExperimentState.Running;

        Debug.Log($"[ExperimentController] STARTED | seed={Seed.Value} | mask={ActiveCubeMask.Value} | duration={Duration.Value}");
        SaveRandomizationMemory(mask);

        // Clear old UI locally if you restart
        if (spawnedEndUi != null)
        {
            Destroy(spawnedEndUi);
            spawnedEndUi = null;
        }
    }

    private void ResetExperimentInternal()
    {
        State.Value = ExperimentState.Waiting;
        TotalCollected.Value = 0;
        ActiveCubeMask.Value = 0;
        StartServerTime.Value = 0;

        if (spawnedEndUi != null)
        {
            Destroy(spawnedEndUi);
            spawnedEndUi = null;
        }
    }

    // ===== Randomization / Mask selection =====
    private uint ChooseActiveCubesMask(int seed)
    {
        if (lastRunWasRandom && lastRandomMask != 0)
        {
            uint complement = 0u;

            for (int i = 0; i < totalCubes; i++)
            {
                uint bit = 1u << i;
                bool wasActive = (lastRandomMask & bit) != 0;
                if (!wasActive)
                    complement |= bit;
            }

            List<int> ids = new List<int>();
            for (int i = 0; i < totalCubes; i++)
            {
                if ((complement & (1u << i)) != 0)
                    ids.Add(i);
            }

            uint mask = 0u;
            int count = Mathf.Min(cubesToEnable, ids.Count);
            for (int k = 0; k < count; k++)
                mask |= (1u << ids[k]);

            lastRunWasRandom = false;
            Debug.Log($"[ExperimentController] Using complement mask={mask}");
            return mask;
        }

        UnityEngine.Random.InitState(seed);
        List<int> allIds = new List<int>();
        for (int i = 0; i < totalCubes; i++)
            allIds.Add(i);

        for (int i = 0; i < allIds.Count; i++)
        {
            int j = UnityEngine.Random.Range(i, allIds.Count);
            (allIds[i], allIds[j]) = (allIds[j], allIds[i]);
        }

        uint randomMask = 0u;
        int enableCount = Mathf.Min(cubesToEnable, totalCubes);
        for (int k = 0; k < enableCount; k++)
            randomMask |= (1u << allIds[k]);

        lastRunWasRandom = true;
        lastRandomMask = randomMask;

        Debug.Log($"[ExperimentController] Generated random mask={randomMask} (seed={seed})");
        return randomMask;
    }

    private void SaveRandomizationMemory(uint randomMask)
    {
        PlayerPrefs.SetInt($"{persistenceKey}_lastRunWasRandom", lastRunWasRandom ? 1 : 0);
        PlayerPrefs.SetString($"{persistenceKey}_lastRandomMask", randomMask.ToString());
        PlayerPrefs.Save();
    }

    private void LoadRandomizationMemory()
    {
        lastRunWasRandom = PlayerPrefs.GetInt($"{persistenceKey}_lastRunWasRandom", 0) == 1;

        string maskStr = PlayerPrefs.GetString($"{persistenceKey}_lastRandomMask", "0");
        if (!uint.TryParse(maskStr, out lastRandomMask))
            lastRandomMask = 0;

        Debug.Log($"[ExperimentController] Loaded randomization memory: lastRunWasRandom={lastRunWasRandom}, lastRandomMask={lastRandomMask}");
    }

    // Called by PlayerScore on server
    public void NotifyExperimentCubeCollected()
    {
        if (!IsServer)
            return;

        if (State.Value != ExperimentState.Running)
            return;

        TotalCollected.Value += 1;

        if (TotalCollected.Value >= cubesToEnable)
        {
            EndExperimentInternal(ExperimentEndReason.AllCubesCollected);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void NotifyExperimentCubeCollectedServerRpc()
    {
        if (State.Value != ExperimentState.Running)
            return;

        TotalCollected.Value += 1;

        if (TotalCollected.Value >= cubesToEnable)
        {
            EndExperimentInternal(ExperimentEndReason.AllCubesCollected);
        }
    }

    // ===== NEW: server updates scoreboard here =====
    public void SetScoreForClient_Server(ulong clientId, int newScore)
    {
        if (!IsServer)
            return;

        if (clientId == 0)
            HostScore.Value = newScore;
        else
            GuestScore.Value = newScore;
    }

    // ===== End logic =====
    private void EndExperimentInternal(ExperimentEndReason reason)
    {
        if (!IsServer)
            return;

        if (State.Value == ExperimentState.Ended)
            return;

        State.Value = ExperimentState.Ended;

        remainingSecondsCached = Mathf.Max(0f, (float)(Duration.Value - (NetworkManager.Singleton.ServerTime.Time - StartServerTime.Value)));
        endReasonCached = reason;

        // Uses authoritative scoreboard now (no FindObjectsOfType)
        GetHostAndGuestScoresFromPlayers(out hostIdCached, out hostScoreCached, out guestIdCached, out guestScoreCached);

        ShowEndUIClientRpc(hostIdCached, hostScoreCached, guestIdCached, guestScoreCached, remainingSecondsCached, (byte)endReasonCached);

        Debug.Log($"[ExperimentController] ENDED | reason={reason} | remaining={remainingSecondsCached:0.0}s | totalCollected={TotalCollected.Value} | HostScore={hostScoreCached} GuestScore={guestScoreCached}");
    }

    // NOTE: name kept to avoid changing other code structure, but it now uses the controller scoreboard.
    private void GetHostAndGuestScoresFromPlayers(out ulong hostId, out int hostScore, out ulong guestId, out int guestScore)
    {
        hostId = 0;

        // Try to detect the current guest client id (first non-zero connected client)
        guestId = 0;
        if (NetworkManager.Singleton != null)
        {
            foreach (var id in NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (id != 0) { guestId = id; break; }
            }
        }

        hostScore = HostScore.Value;
        guestScore = GuestScore.Value;
    }

    // =========================
    // FULL END UI SPAWN METHOD
    // =========================
    [ClientRpc]
    private void ShowEndUIClientRpc(
        ulong hostId, int hostScore,
        ulong guestId, int guestScore,
        float remainingSeconds, byte reasonByte)
    {
        if (endUiPrefab == null)
        {
            Debug.LogWarning("[ExperimentController] End UI prefab is not assigned. Cannot show End UI.");
            return;
        }

        // Prevent stacking
        if (spawnedEndUi != null)
        {
            Destroy(spawnedEndUi);
            spawnedEndUi = null;
        }

        Transform camT = GetLocalCameraTransform();
        if (camT == null)
        {
            Debug.LogWarning("[ExperimentController] No local camera found. Cannot head-lock End UI.");
            return;
        }

        // Instantiate with prefab scale intact
        spawnedEndUi = Instantiate(endUiPrefab);

        // Parent to camera but DO NOT change localScale (keeps prefab's tuned size)
        spawnedEndUi.transform.SetParent(camT, worldPositionStays: false);

        // Position only (head-locked)
        spawnedEndUi.transform.localPosition = new Vector3(0f, endUiHeadLockedVerticalOffset, endUiHeadLockedDistance);
        spawnedEndUi.transform.localRotation = Quaternion.identity;

        // Decide what "Your" and "Other" mean for THIS client
        ulong localId = (NetworkManager.Singleton != null) ? NetworkManager.Singleton.LocalClientId : ulong.MaxValue;

        int yourScore;
        int otherScore;

        // If we can match localId to host/guest, map correctly
        if (localId == hostId)
        {
            yourScore = hostScore;
            otherScore = guestScore;
        }
        else if (localId == guestId)
        {
            yourScore = guestScore;
            otherScore = hostScore;
        }
        else
        {
            // Fallback
            yourScore = hostScore;
            otherScore = guestScore;
        }

        // Fill UI text (no reason shown to participants)
        EndExperimentUI ui = spawnedEndUi.GetComponent<EndExperimentUI>();
        if (ui != null)
        {
            string title = "Experiment finished";
            string body =
                $"Your Score: {yourScore}\n" +
                $"Other Player: {otherScore}\n\n" +
                "Please remember your score.";

            ui.SetText(title, body);
        }

        // Researcher detail stays in console (BOTH participants)
        Debug.Log(
            $"[ExperimentController] END UI shown. LocalId={localId} | HostId={hostId} HostScore={hostScore} | GuestId={guestId} GuestScore={guestScore} | " +
            $"Reason={(ExperimentEndReason)reasonByte}, Remaining={remainingSeconds:0.0}s");

        // Extra clear “save this” line for researchers (BOTH participants)
        Debug.Log($"[EXPERIMENT RESULT] YourScore={yourScore} | OtherPlayerScore={otherScore} | TotalCollected={TotalCollected.Value}");
    }

    private BoxCollider EnsureEndUiBoxCollider(GameObject uiRoot)
    {
        RectTransform rt = uiRoot.GetComponentInChildren<RectTransform>();
        if (rt == null)
            return uiRoot.GetComponent<BoxCollider>() ?? uiRoot.AddComponent<BoxCollider>();

        BoxCollider col = uiRoot.GetComponent<BoxCollider>();
        if (col == null) col = uiRoot.AddComponent<BoxCollider>();

        float width = rt.rect.width * rt.lossyScale.x;
        float height = rt.rect.height * rt.lossyScale.y;
        float depth = 0.02f;

        col.center = uiRoot.transform.InverseTransformPoint(rt.position);
        col.size = new Vector3(Mathf.Abs(width), Mathf.Abs(height), depth);

        col.isTrigger = true;
        return col;
    }

    private void ResolveEndUiOverlap(Transform uiT, BoxCollider uiCol, Vector3 camPos)
    {
        if (uiCol == null) return;

        const int maxSteps = 20;
        const float stepSize = 0.05f;

        for (int i = 0; i < maxSteps; i++)
        {
            Vector3 worldCenter = uiCol.transform.TransformPoint(uiCol.center);
            Vector3 halfExtents = Vector3.Scale(uiCol.size * 0.5f, uiCol.transform.lossyScale);

            Collider[] hits = Physics.OverlapBox(
                worldCenter,
                halfExtents,
                uiCol.transform.rotation,
                endUiBlockerMask,
                QueryTriggerInteraction.Ignore
            );

            bool overlapping = false;
            for (int h = 0; h < hits.Length; h++)
            {
                if (hits[h] == uiCol) continue;
                overlapping = true;
                break;
            }

            if (!overlapping)
                return;

            Vector3 dirToCam = (camPos - uiT.position);
            dirToCam.y = 0f;
            if (dirToCam.sqrMagnitude < 0.0001f) dirToCam = -uiT.forward;
            dirToCam.Normalize();

            uiT.position += dirToCam * stepSize;

            float dist = Vector3.Distance(new Vector3(camPos.x, 0f, camPos.z), new Vector3(uiT.position.x, 0f, uiT.position.z));
            if (dist <= endUiMinDistance)
                return;
        }
    }

    private Transform GetLocalCameraTransform()
    {
        if (Camera.main != null)
            return Camera.main.transform;

        Camera[] cams = FindObjectsOfType<Camera>(true);
        foreach (var c in cams)
        {
            if (c != null && c.isActiveAndEnabled)
                return c.transform;
        }

        return null;
    }

    private static string BuildEndTitle(ExperimentEndReason reason)
    {
        switch (reason)
        {
            case ExperimentEndReason.TimerRanOut: return "Time's up";
            case ExperimentEndReason.AllCubesCollected: return "All cubes collected";
            case ExperimentEndReason.Manual: return "Experiment ended";
            default: return "Experiment ended";
        }
    }

    private string BuildEndBody(ulong hostId, int hostScore, ulong guestId, int guestScore, float remainingSeconds, ExperimentEndReason reason)
    {
        ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;

        string hostLabel = (localId == hostId) ? "You (Host)" : "Host";
        string guestLabel = (localId == guestId) ? "You (Guest)" : "Guest";

        string reasonLine = reason switch
        {
            ExperimentEndReason.TimerRanOut => "Reason: timer ran out",
            ExperimentEndReason.AllCubesCollected => "Reason: all active cubes deposited",
            ExperimentEndReason.Manual => "Reason: ended by researcher",
            _ => "Reason: ended"
        };

        string timeLine = $"Time remaining: {Mathf.Max(0f, remainingSeconds):0.0}s";

        return $"{reasonLine}\n{timeLine}\n\n{hostLabel}: {hostScore}\n{guestLabel}: {guestScore}";
    }

    private struct EndSummary
    {
        public string Title;
        public string ParticipantBody;
        public string ConsoleBody;
    }

    private EndSummary BuildEndSummary(
        ulong hostId, int hostScore,
        ulong guestId, int guestScore,
        float remainingSeconds,
        ExperimentEndReason reason)
    {
        ulong localId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;

        string hostLabel = (localId == hostId) ? "You (Host)" : "Host";
        string guestLabel = (localId == guestId) ? "You (Guest)" : "Guest";

        string participantBody =
            $"{hostLabel}: {hostScore}\n" +
            $"{guestLabel}: {guestScore}\n\n" +
            "Please remember your score.";

        string consoleBody =
            $"reason={reason}, remaining={Mathf.Max(0f, remainingSeconds):0.0}s, " +
            $"{hostLabel}={hostScore}, {guestLabel}={guestScore}";

        return new EndSummary
        {
            Title = "Experiment finished",
            ParticipantBody = participantBody,
            ConsoleBody = consoleBody
        };
    }

    private static List<int> GetActiveCubeIdsFromMask(uint mask, int totalCubes)
    {
        var ids = new List<int>(totalCubes);
        for (int i = 0; i < totalCubes; i++)
        {
            if ((mask & (1u << i)) != 0)
                ids.Add(i);
        }
        return ids;
    }

    private static string FormatCubeIdList(List<int> ids)
    {
        // Example output: "0, 3, 5, 7, 9, 11, 12, 14, 17, 19"
        return ids.Count == 0 ? "(none)" : string.Join(", ", ids);
    }

    [ClientRpc]
    private void LogActiveCubeIdsClientRpc(uint mask, int totalCubes, int seed, bool wasComplementRun)
    {
        var ids = GetActiveCubeIdsFromMask(mask, totalCubes);
        Debug.Log(
            $"[ExperimentController] Active cubes ({ids.Count}/{totalCubes}) " +
            $"Seed={seed} | Mode={(wasComplementRun ? "COMPLEMENT" : "RANDOM")} | IDs: {FormatCubeIdList(ids)}"
        );
    }
}

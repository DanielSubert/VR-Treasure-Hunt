using System;
using System.IO;
using System.Text;
using Unity.Netcode;
using UnityEngine;

public class LocalExperimentEventLogger : MonoBehaviour
{
    public static LocalExperimentEventLogger Instance { get; private set; }

    [Header("IDs (set in Inspector)")]
    [Tooltip("This machine's participant ID, e.g., P012. Used in filename and written to each row.")]
    public string participantLabel = "P000";

    [Tooltip("Same on BOTH machines for the pair, e.g., Pair07. Written to each row.")]
    public string pairLabel = "";

    [Tooltip("Optional: condition label, e.g., A/B. Written to each row.")]
    public string conditionLabel = "";

    [Header("What to Log")]
    [Tooltip("Logs only grabs of objects tagged 'Treasure' (during Running).")]
    public bool logTreasureGrabs = true;

    [Tooltip("Logs grabs of ANY grabbable object (during Running). If enabled, treasure-only is effectively included too.")]
    public bool logAllObjectGrabs = false;

    [Header("Output")]
    public bool logToConsole = true;
    public bool logToCsv = true;

    [Tooltip("CSV filename prefix.")]
    public string csvFilePrefix = "ExperimentLog";

    [Tooltip("Also include an absolute UTC timestamp column in the CSV (helps cross-device alignment).")]
    public bool includeUtcColumn = true;

    [Header("Across Play Mode Sessions")]
    [Tooltip("IMPORTANT for your workflow: keeps ONE csv per participant+machine and appends across stopping/starting Play Mode.")]
    public bool appendAcrossPlaySessions = true;

    private StreamWriter _writer;
    private string _filePath;

    // Folder inside the user's Documents where CSVs will be saved
    private const string LOG_FOLDER_NAME = "Timestamp Data";

    // Persist run index across play sessions (keyed by participant + role)
    private string _prefsKeyRunIndex;
    private int _currentRunIndex = 0;
    private ExperimentState _lastState = ExperimentState.Waiting;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        BuildPrefsKeys();

        if (appendAcrossPlaySessions)
            _currentRunIndex = PlayerPrefs.GetInt(_prefsKeyRunIndex, 0);

        if (logToCsv)
            OpenCsv();

        if (ExperimentController.Instance != null)
            _lastState = ExperimentController.Instance.State.Value;
    }

    private void Update()
    {
        if (ExperimentController.Instance == null)
            return;

        var state = ExperimentController.Instance.State.Value;
        if (state == _lastState)
            return;

        // Entering Running => new run
        if (state == ExperimentState.Running)
        {
            _currentRunIndex++;

            if (appendAcrossPlaySessions)
                PlayerPrefs.SetInt(_prefsKeyRunIndex, _currentRunIndex);

            LogSystemEvent("RUN_START");
        }

        // Leaving Running => mark run end
        if (_lastState == ExperimentState.Running && state != ExperimentState.Running)
        {
            LogSystemEvent("RUN_END");
        }

        _lastState = state;
    }

    private void OnApplicationQuit() => CloseCsv();

    // Important for Editor: OnDisable also happens when exiting Play Mode
    private void OnDisable() => CloseCsv();

    private void BuildPrefsKeys()
    {
        string role = GetLocalRoleString();
        string pid = Sanitize(participantLabel);
        _prefsKeyRunIndex = $"{csvFilePrefix}_RunIndex_{pid}_{role}";
    }

    private void OpenCsv()
    {
        try
        {
            string role = GetLocalRoleString();
            string pid = Sanitize(participantLabel);

            // Deterministic filename so it keeps appending for that participant on that machine.
            string fileName = $"{csvFilePrefix}_{pid}_{role}.csv";
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string logFolder = Path.Combine(documentsPath, LOG_FOLDER_NAME);

            // Ensure the folder exists (creates it if missing)
            Directory.CreateDirectory(logFolder);

            // Final file path
            _filePath = Path.Combine(logFolder, fileName);

            bool fileExists = File.Exists(_filePath);

            _writer = new StreamWriter(_filePath, append: (appendAcrossPlaySessions && fileExists), Encoding.UTF8)
            {
                AutoFlush = true
            };

            // Write header only if it's a new file
            if (!fileExists)
                WriteHeader();

            if (logToConsole)
            {
                Debug.Log($"[LocalExperimentEventLogger] CSV logging ON: {_filePath}");
                Debug.Log($"[LocalExperimentEventLogger] persistentDataPath: {Application.persistentDataPath}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LocalExperimentEventLogger] Failed to open CSV: {e}");
            logToCsv = false;
        }
    }
     
    private void WriteHeader()
    {
        if (includeUtcColumn)
        {
            _writer.WriteLine("local_iso,pair,participant,condition,elapsed_s,event,hand,object_name,object_tag,object_netId,local_clientId,is_host");
        }
        else
        {
            _writer.WriteLine("pair,participant,condition,elapsed_s,event,hand,object_name,object_tag,object_netId,local_clientId,is_host");
        }
    }

    private void CloseCsv()
    {
        try
        {
            _writer?.Flush();
            _writer?.Close();
            _writer = null;
        }
        catch { /* ignore */ }
    }

    /// <summary>
    /// Called locally when the user grabs something.
    /// </summary>
    public void LogGrab(GameObject grabbedObject, string hand, NetworkObject netObjOrNull = null)
    {
        if (!ShouldLogObject(grabbedObject))
            return;

        double elapsed = GetElapsedSecondsSinceRunStart();
        if (elapsed < 0)
            return;

        WriteRow("GRAB", hand, grabbedObject, netObjOrNull, elapsed);

        if (logToConsole)
        {
            string objName = grabbedObject != null ? grabbedObject.name : "NULL";
            Debug.Log($"[LOG {GetLocalRoleString()}] pair={pairLabel} pid={participantLabel} t={elapsed:F3}s | GRAB | {hand} | {objName}");
        }
    }

    public void LogCollect(GameObject collectedObject, string hand, NetworkObject netObjOrNull = null)
    {
        // Only log during experiment Running
        if (ExperimentController.Instance == null)
            return;

        if (ExperimentController.Instance.State.Value != ExperimentState.Running)
            return;

        if (collectedObject == null)
            return;

        // Only log treasure collection
        if (!collectedObject.CompareTag("Treasure"))
            return;

        double elapsed = GetElapsedSecondsSinceRunStart();
        if (elapsed < 0)
            return;

        WriteRow("COLLECT", hand, collectedObject, netObjOrNull, elapsed);

        if (logToConsole)
            Debug.Log($"[LOG {GetLocalRoleString()}] pair={pairLabel} pid={participantLabel} t={elapsed:F3}s | COLLECT | {hand} | {collectedObject.name}");
    }

    private void LogSystemEvent(string evt)
    {
        double elapsed = GetElapsedSecondsSinceRunStart();
        if (elapsed < 0) elapsed = 0;

        WriteRow(evt, "", null, null, elapsed);

        if (logToConsole)
            Debug.Log($"[LOG {GetLocalRoleString()}] pair={pairLabel} pid={participantLabel} t={elapsed:F3}s | {evt}");
    }

    private void WriteRow(string evt, string hand, GameObject obj, NetworkObject netObjOrNull, double elapsed)
    {
        if (!logToCsv || _writer == null)
            return;

        string objName = obj != null ? obj.name : "";
        string objTag = obj != null ? obj.tag : "";
        string netId = (netObjOrNull != null && netObjOrNull.IsSpawned) ? netObjOrNull.NetworkObjectId.ToString() : "";

        ulong localClientId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 9999;
        bool isHost = NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

        string pid = participantLabel ?? "";
        string pair = pairLabel ?? "";
        string cond = conditionLabel ?? "";

        if (includeUtcColumn)
        {
            string localIso = DateTime.Now.ToString("O");
            _writer.WriteLine($"{localIso},{Escape(pair)},{Escape(pid)},{Escape(cond)},{elapsed:F3},{evt},{Escape(hand)},{Escape(objName)},{Escape(objTag)},{netId},{localClientId},{isHost}");
        }
        else
        {
            _writer.WriteLine($"{Escape(pair)},{Escape(pid)},{Escape(cond)},{elapsed:F3},{evt},{Escape(hand)},{Escape(objName)},{Escape(objTag)},{netId},{localClientId},{isHost}");
        }
    }

    private bool ShouldLogObject(GameObject obj)
    {
        // Only log during experiment Running
        if (ExperimentController.Instance == null)
            return false;

        if (ExperimentController.Instance.State.Value != ExperimentState.Running)
            return false;

        if (obj == null)
            return false;

        bool isTreasure = obj.CompareTag("Treasure");

        if (logAllObjectGrabs)
            return true;

        if (logTreasureGrabs && isTreasure)
            return true;

        return false;
    }

    /// <summary>
    /// elapsed_s = ServerTime - StartServerTime (time since THIS RUN started)
    /// </summary>
    private double GetElapsedSecondsSinceRunStart()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            return -1;

        if (ExperimentController.Instance == null)
            return -1;

        double start = ExperimentController.Instance.StartServerTime.Value;
        if (start <= 0)
            return -1;

        return NetworkManager.Singleton.ServerTime.Time - start;
    }

    private static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
        {
            s = s.Replace("\"", "\"\"");
            return $"\"{s}\"";
        }
        return s;
    }

    private static string Sanitize(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "P000";
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');
        return s.Trim();
    }

    private static string GetLocalRoleString()
    {
        if (NetworkManager.Singleton == null) return "Offline";
        if (NetworkManager.Singleton.IsHost) return "Host";
        if (NetworkManager.Singleton.IsClient) return "Client";
        return "Unknown";
    }

    /// <summary>
    /// Optional: if you ever re-use the same participantLabel by accident and want to reset run_index.
    /// </summary>
    public void ResetRunIndexForCurrentParticipant()
    {
        BuildPrefsKeys();
        PlayerPrefs.DeleteKey(_prefsKeyRunIndex);
        _currentRunIndex = 0;

        if (logToConsole)
            Debug.Log($"[LocalExperimentEventLogger] Reset run_index for participant={participantLabel} role={GetLocalRoleString()}");
    }
}

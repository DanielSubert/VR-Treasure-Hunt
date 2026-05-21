using TMPro;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Optional score UI script.
/// Reads from PlayerScore components (NOT BasketTrigger) and displays Your/Other scores.
/// If you already use BasketTrigger's UI, you can delete this script.
/// </summary>
public class FloatingScoreUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;

    private PlayerScore myPlayerScore;

    private void Awake()
    {
        if (scoreText == null)
            scoreText = GetComponentInChildren<TextMeshProUGUI>(true);
    }

    private void Start()
    {
        // Try to find the local player's PlayerScore
        TryCacheLocalPlayerScore();
        UpdateText();
    }

    private void Update()
    {
        if (myPlayerScore == null)
            TryCacheLocalPlayerScore();

        UpdateText();
    }

    private void TryCacheLocalPlayerScore()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient)
            return;

        var localClient = NetworkManager.Singleton.LocalClient;
        if (localClient == null || localClient.PlayerObject == null)
            return;

        myPlayerScore = localClient.PlayerObject.GetComponent<PlayerScore>();
        if (myPlayerScore == null)
            myPlayerScore = localClient.PlayerObject.GetComponentInChildren<PlayerScore>(true);
    }

    private int GetOtherScore()
    {
        if (NetworkManager.Singleton == null) return 0;
        ulong localId = NetworkManager.Singleton.LocalClientId;

        PlayerScore[] all = FindObjectsOfType<PlayerScore>(true);
        foreach (var ps in all)
        {
            if (ps == null || !ps.IsSpawned) continue;
            if (ps.OwnerClientId != localId)
                return ps.Score.Value;
        }

        return 0;
    }

    private void UpdateText()
    {
        if (scoreText == null) return;

        // If experiment hasn't started, you can show waiting/tutorial text if you want
        if (ExperimentController.Instance == null ||
            ExperimentController.Instance.State.Value != ExperimentState.Running)
        {
            scoreText.text = "Waiting for experiment…";
            return;
        }

        int myScore = myPlayerScore != null ? myPlayerScore.Score.Value : 0;
        int otherScore = GetOtherScore();

        scoreText.text = $"Your Score: {myScore}\nOther Player: {otherScore}";
    }
}


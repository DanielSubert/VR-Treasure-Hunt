using TMPro;
using Unity.Netcode;
using UnityEngine;

public class ExperimentTimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;

    private ExperimentController controller;

    private void Awake()
    {
        if (timerText == null)
            timerText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        controller = ExperimentController.Instance;
        SetTimerTextWaiting();
    }

    private void Update()
    {
        if (timerText == null)
            return;

        if (controller == null)
            controller = ExperimentController.Instance;

        if (controller == null || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient)
        {
            SetTimerTextWaiting();
            return;
        }

        switch (controller.State.Value)
        {
            case ExperimentState.Waiting:
                SetTimerTextWaiting();
                break;

            case ExperimentState.Running:
                SetTimerTextRunning();
                break;

            case ExperimentState.Ended:
                SetTimerTextEnded();
                break;
        }
    }

    private void SetTimerTextWaiting()
    {
        timerText.text = "--:--";
    }

    private void SetTimerTextEnded()
    {
        timerText.text = "00:00";
    }

    private void SetTimerTextRunning()
    {
        double now = NetworkManager.Singleton.ServerTime.Time;
        double elapsed = now - controller.StartServerTime.Value;
        float remaining = Mathf.Max(0f, controller.Duration.Value - (float)elapsed);

        int totalSeconds = Mathf.CeilToInt(remaining);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text = $"{minutes:00}:{seconds:00}";
    }
}


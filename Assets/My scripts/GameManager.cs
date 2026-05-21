using UnityEngine;

/// <summary>
/// Legacy script. The experiment is started by the server via ExperimentController (Context Menu / server logic).
/// This remains only to prevent compile errors if referenced in the project.
/// </summary>
public class GameManager : MonoBehaviour
{
    public void StartExperiment()
    {
        Debug.Log("[GameManager] StartExperiment() is legacy. Use ExperimentController Start Experiment (Editor) on the server.");
    }
}



using UnityEngine;

/// <summary>
/// Legacy script from the old flow where BasketTrigger had BeginExperiment().
/// Not needed anymore because BasketTrigger auto-switches UI based on ExperimentController.State.
/// Keep this only to avoid compile errors if it is still referenced.
/// </summary>
public class BasketCounterStarter : MonoBehaviour
{
    private void Start()
    {
        // Intentionally left blank.
        // You can remove this component from the prefab/scene safely.
    }
}



using UnityEngine;

public class InteractorHandedness : MonoBehaviour
{
    public enum Hand
    {
        Left,
        Right
    }

    [Tooltip("Set this on the controller/interactor object in the Inspector.")]
    public Hand handedness = Hand.Left;
}

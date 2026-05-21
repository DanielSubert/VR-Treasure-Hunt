using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DisallowMultipleComponent]
public class NetworkedCubeGate : MonoBehaviour
{
    [Header("Unique ID 0..19")]
    [SerializeField] private int cubeId = 0;

    [Header("Behavior")]
    [Tooltip("If true: colliders are NEVER disabled (prevents cubes falling through the world while hidden).")]
    [SerializeField] private bool keepCollidersEnabledAlways = true;

    [Tooltip("If true: XRGrabInteractable is disabled while hidden.")]
    [SerializeField] private bool disableGrabWhenHidden = true;

    [Tooltip("If true: renderers are disabled while hidden.")]
    [SerializeField] private bool disableRenderersWhenHidden = true;

    private Collider[] cachedColliders;
    private Renderer[] cachedRenderers;
    private XRGrabInteractable grab;

    private ExperimentController controller;

    private void Awake()
    {
        cachedColliders = GetComponentsInChildren<Collider>(true);
        cachedRenderers = GetComponentsInChildren<Renderer>(true);
        grab = GetComponentInChildren<XRGrabInteractable>(true);

        controller = ExperimentController.Instance;
    }

    private void OnEnable()
    {
        StartCoroutine(GateRoutine());
    }

    private IEnumerator GateRoutine()
    {
        // Give ExperimentController time to spawn on clients
        yield return null;

        while (true)
        {
            if (controller == null)
                controller = ExperimentController.Instance;

            ApplyGateState();
            yield return new WaitForSeconds(0.2f);
        }
    }

    private void ApplyGateState()
    {
        if (controller == null)
            return;

        bool running = controller.State.Value == ExperimentState.Running;

        // If not running: always hidden
        if (!running)
        {
            SetHidden(true);
            return;
        }

        // Running: active only if this cube's bit is set
        bool active = IsActiveFromMask(controller.ActiveCubeMask.Value, cubeId);
        SetHidden(!active);
    }

    private bool IsActiveFromMask(uint mask, int id)
    {
        if (id < 0 || id >= 32) return false;
        return (mask & (1u << id)) != 0;
    }

    private void SetHidden(bool hidden)
    {
        // Renderers
        if (disableRenderersWhenHidden && cachedRenderers != null)
        {
            foreach (var r in cachedRenderers)
                if (r != null) r.enabled = !hidden;
        }

        // Grab
        if (disableGrabWhenHidden && grab != null)
            grab.enabled = !hidden;

        // Colliders
        if (!keepCollidersEnabledAlways && cachedColliders != null)
        {
            foreach (var c in cachedColliders)
                if (c != null) c.enabled = !hidden;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (cubeId < 0) cubeId = 0;
        if (cubeId > 19) cubeId = 19;
    }
#endif
}


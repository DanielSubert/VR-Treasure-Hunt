using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class CubeSpawnDebugger : MonoBehaviour
{
    [SerializeField] private float reportDelay = 0.5f;

    private ExperimentController controller;
    private FieldInfo cubeIdField;

    private void Awake()
    {
        cubeIdField = typeof(NetworkedCubeGate).GetField("cubeId", BindingFlags.NonPublic | BindingFlags.Instance);
        if (cubeIdField == null)
            Debug.LogError("[CubeSpawnDebugger] Could not find private field 'cubeId' in NetworkedCubeGate.");
    }

    private void Start()
    {
        controller = ExperimentController.Instance;
        Invoke(nameof(Report), reportDelay);
    }

    private void Report()
    {
        controller = controller != null ? controller : ExperimentController.Instance;
        if (controller == null)
        {
            Debug.LogWarning("[CubeSpawnDebugger] No ExperimentController found.");
            return;
        }

        uint mask = controller.ActiveCubeMask.Value;
        var gates = FindObjectsOfType<NetworkedCubeGate>(true);

        int expected = CountBits(mask);
        Debug.Log($"[CubeSpawnDebugger] Mask={mask} expectedActiveBits={expected}");

        foreach (var gate in gates)
        {
            int id = (int)cubeIdField.GetValue(gate);
            bool active = ((mask & (1u << id)) != 0) && controller.State.Value == ExperimentState.Running;
            var rend = gate.GetComponentInChildren<Renderer>(true);
            Vector3 pos = gate.transform.position;

            Debug.Log($"[CubeSpawnDebugger] {(active ? "ACTIVE" : "INACTIVE")} id={id} name={gate.name} rendererEnabled={(rend ? rend.enabled : false)} pos={pos}");
        }
    }

    private int CountBits(uint x)
    {
        int count = 0;
        while (x != 0)
        {
            x &= (x - 1);
            count++;
        }
        return count;
    }
}


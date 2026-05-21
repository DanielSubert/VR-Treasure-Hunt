using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class JointLockOnStart : MonoBehaviour
{
    private ConfigurableJoint cj;

    void Start()
    {
        cj = GetComponent<ConfigurableJoint>();
        if (cj != null)
        {
            cj.targetRotation = Quaternion.identity;
            cj.angularXDrive = CreateDrive(30, 10);  // optional override
        }
    }

    JointDrive CreateDrive(float spring, float damper)
    {
        JointDrive drive = new JointDrive();
        drive.positionSpring = spring;
        drive.positionDamper = damper;
        drive.maximumForce = Mathf.Infinity;
        return drive;
    }
}


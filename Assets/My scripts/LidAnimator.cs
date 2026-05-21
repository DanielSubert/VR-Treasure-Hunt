using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LidAnimator : MonoBehaviour
{
    public Transform lid;
    public float openAngle = -120f;
    public float speed = 3f;
    private bool isOpen = false;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    void Start()
    {
        closedRotation = lid.localRotation;
        openRotation = Quaternion.Euler(openAngle, 0, 0) * closedRotation;
    }

    public void ToggleLid()
    {
        isOpen = !isOpen;
        StopAllCoroutines();
        StartCoroutine(RotateLid(isOpen ? openRotation : closedRotation));
    }

    IEnumerator RotateLid(Quaternion targetRot)
    {
        while (Quaternion.Angle(lid.localRotation, targetRot) > 0.1f)
        {
            lid.localRotation = Quaternion.Slerp(lid.localRotation, targetRot, Time.deltaTime * speed);
            yield return null;
        }
        lid.localRotation = targetRot;
    }
}

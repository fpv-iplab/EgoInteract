using System;
using System.Collections;
using UnityEngine;

public class GraspController : GraspControllerBase
{
    public override void InitHandPosition()
    {
        Vector3 position = hand.agentManager.transform.position;

        Vector3 direction;

        float t = 0.7f; // 0 = position, 1 = target
        Vector3 newPosition = Vector3.Lerp(position, currentTargetObject.position, t);
        newPosition.y = currentTargetObject.position.y + 0.3f;
        hand.transform.position = newPosition;

        hand.transform.rotation = Quaternion.identity;
        // point the y axis of the hand to the target object
        Vector3 up = hand.transform.up;
        direction = (currentTargetObject.position - hand.transform.position).normalized;
        Vector3 newUp = Vector3.Cross(direction, up).normalized;
        Quaternion targetRotation = Quaternion.LookRotation(newUp, -direction);
        hand.transform.rotation = targetRotation;
    }

    protected override void GraspImpl(GameObject targetObject)
    {
        InitHandPosition();
        StartCoroutine(GraspCoroutine());
    }

    public override IEnumerator ReleaseOnSurface(GameObject targetObject, Vector3 candidatePosition)
    {
        throw new NotImplementedException();
    }
}

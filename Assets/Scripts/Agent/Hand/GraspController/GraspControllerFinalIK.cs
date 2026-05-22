using System.Collections;
using RootMotion.FinalIK;
using UnityEngine;

/// <summary>
/// Grasp controller implementation using Final IK
/// </summary>
public class GraspControllerFinalIK : GraspControllerBase
{
    private FullBodyBipedIK fullBodyBipedIK;

    public override void InitHandPosition()
    {
        fullBodyBipedIK =
            hand.agentManager.handGraspSystemContainer.GetComponentInChildren<FullBodyBipedIK>();
        if (fullBodyBipedIK == null)
        {
            Debug.LogError("No FullBodyBipedIK component found in hand grasp system container.");
            return;
        }

        fullBodyBipedIK.gameObject.transform.position = hand.agentManager.transform.position;
        fullBodyBipedIK.gameObject.transform.rotation = hand.agentManager.transform.rotation;

        fullBodyBipedIK.solver.leftHandEffector.positionWeight = 0f;
        fullBodyBipedIK.solver.rightHandEffector.positionWeight = 0f;

        TransformUtils.CopyTransformHierarchy(
            hand.agentManager.transform,
            fullBodyBipedIK.gameObject.transform
        );

        IKEffector effector = hand.isLeftHand
            ? fullBodyBipedIK.solver.leftHandEffector
            : fullBodyBipedIK.solver.rightHandEffector;

        effector.positionWeight = 1f;
        effector.rotationWeight = 1f;

        ObjectBoundsInfo objectBoundsInfo = currentTargetObject.GetComponent<ObjectBoundsInfo>();
        effector.target.position = objectBoundsInfo.GetTopPosition() + Vector3.up * 0.1f;
        StartCoroutine(CorrectRotation(effector));
    }

    private IEnumerator CorrectRotation(IKEffector effector, int maxIterations = 20)
    {
        Transform target = effector.target;
        Transform effectorBone = effector.bone;

        fullBodyBipedIK.solver.Update();
        yield return new WaitForFixedUpdate();
        target.position = effectorBone.position;
        target.rotation = effectorBone.rotation;

        // Reset X and Z rotation
        target.rotation = Quaternion.Euler(0f, target.rotation.eulerAngles.y, 0f);
        fullBodyBipedIK.solver.Update();
        yield return new WaitForFixedUpdate();

        for (int i = 0; i < maxIterations; i++)
        {
            float angleDiff = Mathf.DeltaAngle(0f, effectorBone.localRotation.eulerAngles.y);
            target.Rotate(target.up, -angleDiff, Space.Self);
            fullBodyBipedIK.solver.Update();
            yield return new WaitForFixedUpdate();
            if (Mathf.Abs(angleDiff) < 1f)
                break;
        }
        float sign = hand.isLeftHand ? 1f : -1f;
        target.Translate(
            x: sign * (hand.distanceBetweenWristAndPalm + 0.05f),
            y: 0,
            z: 0,
            Space.Self
        );
        fullBodyBipedIK.solver.Update();
        yield return new WaitForFixedUpdate();

        for (int i = 0; i < maxIterations; i++)
        {
            float angleDiff = Mathf.DeltaAngle(0f, effectorBone.localRotation.eulerAngles.y);
            target.Rotate(target.up, -angleDiff, Space.Self);
            fullBodyBipedIK.solver.Update();
            yield return new WaitForFixedUpdate();
            if (Mathf.Abs(angleDiff) < 1f)
                break;
        }

        hand.transform.position = effectorBone.position;
        hand.transform.rotation = effectorBone.rotation;

        StartCoroutine(GraspCoroutine());
    }

    protected override void GraspImpl(GameObject targetObject)
    {
        InitHandPosition();
    }

    public override IEnumerator ReleaseOnSurface(GameObject targetObject, Vector3 candidatePosition)
    {
        // Setup
        IKEffector effector = hand.isLeftHand
            ? fullBodyBipedIK.solver.leftHandEffector
            : fullBodyBipedIK.solver.rightHandEffector;
        Transform target = effector.target;
        Transform effectorBone = effector.bone;

        fullBodyBipedIK.gameObject.transform.position = hand.agentManager.transform.position;
        fullBodyBipedIK.gameObject.transform.rotation = hand.agentManager.transform.rotation;
        fullBodyBipedIK.solver.leftHandEffector.positionWeight = 0f;
        fullBodyBipedIK.solver.leftHandEffector.rotationWeight = 0f;
        fullBodyBipedIK.solver.rightHandEffector.positionWeight = 0f;
        fullBodyBipedIK.solver.rightHandEffector.rotationWeight = 0f;

        Transform originalTargetTransform = hand
            .agentManager.GetHandTarget(!hand.isLeftHand)
            .transform;

        target.position = originalTargetTransform.position;
        target.rotation = originalTargetTransform.rotation;

        // Create a fake target object with a box collider of the same size as the original object
        ObjectBoundsInfo objectBoundsInfo = targetObject.GetComponent<ObjectBoundsInfo>();
        GameObject fakeCurrentTargetObject = new GameObject("FakeTargetObject");
        fakeCurrentTargetObject.transform.position = targetObject.transform.position;
        fakeCurrentTargetObject.transform.rotation = targetObject.transform.rotation;
        fakeCurrentTargetObject.transform.parent = target;

        BoxCollider fakeCollider = fakeCurrentTargetObject.AddComponent<BoxCollider>();
        fakeCollider.size = objectBoundsInfo.GetDimensions();

        // Release logic
        effector.positionWeight = 1f;
        target.position = candidatePosition;
        fullBodyBipedIK.solver.Update();
        yield return new WaitForFixedUpdate();
        target.rotation = effectorBone.rotation;

        for (int i = 0; i < 30; i++)
        {
            Vector3 offset =
                candidatePosition - UtilsFunctions.GetBoxColliderBottomWorldPoint(fakeCollider);
            target.position = target.position + offset;
            fullBodyBipedIK.solver.Update();
            yield return new WaitForFixedUpdate();
            target.rotation = effectorBone.rotation;

            offset =
                candidatePosition - UtilsFunctions.GetBoxColliderBottomWorldPoint(fakeCollider);
            if (offset.magnitude < 0.001f)
                break;
        }

        hand.transform.position = effectorBone.position;
        hand.transform.rotation = effectorBone.rotation;
        DestroyImmediate(fakeCurrentTargetObject);

        yield return new WaitForFixedUpdate();
    }
}

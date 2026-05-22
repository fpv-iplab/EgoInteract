using System.Collections;
using System.Linq;
using UnityEngine;

public abstract class GraspTrajectoryExecutorBase : MonoBehaviour
{
    protected AgentManager agentManager;

    protected Transform[] joints,
        jointsTargets;
    protected Quaternion[] initialJointRotations;

    protected Transform handTarget;
    protected Quaternion handStartRotation;

    protected void Awake()
    {
        agentManager = GetComponent<AgentManager>();
    }

    /// <summary>
    /// Preprocess steps before executing the trajectory execution
    /// </summary>
    /// <param name="rightHand"></param>
    /// <param name="jointTargetsParent"></param>
    protected void PreprocessTrajectory(bool rightHand, Transform jointTargetsParent)
    {
        if (jointTargetsParent != null)
        {
            joints = agentManager.GetJointTransforms(rightHand);
            initialJointRotations = new Quaternion[joints.Length];
            jointsTargets = null;
            if (joints != null && jointTargetsParent != null)
            {
                initialJointRotations = new Quaternion[joints.Length];
                jointsTargets = new Transform[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    initialJointRotations[i] = joints[i].localRotation;
                    jointsTargets[i] = UtilsFunctions.FindDeepChild(
                        jointTargetsParent,
                        joints[i].name
                    );
                }
            }
        }
        else
        {
            joints = null;
            initialJointRotations = null;
            jointsTargets = null;
        }
        handTarget = agentManager.GetHandTarget(rightHand).transform;
        handStartRotation = rightHand
            ? agentManager._lastRightHandTargetRotation
            : agentManager._lastLeftHandTargetRotation;
    }

    /// <summary>
    /// Execute the trajectory by moving the hand along the trajectory points
    /// </summary>
    /// <param name="rightHand"></param>
    /// <param name="trajectoryPoints"></param>
    /// <param name="handFinalRotation"></param>
    /// <param name="duration"></param>
    /// <param name="jointTargetsParent"></param>
    /// <returns></returns>
    public IEnumerator ExecuteTrajectory(
        bool rightHand,
        Vector3[] trajectoryPoints,
        Quaternion handFinalRotation,
        float duration,
        Transform jointTargetsParent = null
    )
    {
        PreprocessTrajectory(rightHand, jointTargetsParent);
        yield return ExecuteTrajectoryImpl(
            trajectoryPoints,
            handFinalRotation,
            duration,
            jointTargetsParent
        );
    }

    /// <summary>
    /// Implementation of trajectory execution
    /// </summary>
    /// <param name="trajectoryPoints"></param>
    /// <param name="handFinalRotation"></param>
    /// <param name="duration"></param>
    /// <param name="jointsTargetsParent"></param>
    /// <returns></returns>
    protected abstract IEnumerator ExecuteTrajectoryImpl(
        Vector3[] trajectoryPoints,
        Quaternion handFinalRotation,
        float duration,
        Transform jointTargetsParent = null
    );

    /// <summary>
    /// Update joint rotations based on the current smoothT value
    /// </summary>
    /// <param name="smoothT"></param>
    protected void UpdateJointRotations(float smoothT)
    {
        for (int i = 0; i < joints.Length && i < jointsTargets.Length; i++)
        {
            Transform jointTarget = jointsTargets.First(jt => jt.name == joints[i].name);

            // Interpolazione dalla rotazione iniziale a quella target
            joints[i].localRotation = Quaternion.Slerp(
                initialJointRotations[i],
                jointTarget.localRotation,
                smoothT
            );
        }
    }

    /// <summary>
    /// Stop all ongoing trajectory executions
    /// </summary>
    public void OnIterationEnd()
    {
        StopAllCoroutines();
    }
}

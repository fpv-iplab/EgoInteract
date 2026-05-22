using System.Collections;
using UnityEngine;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;

public abstract class PipelineBase : MonoBehaviour
{
    public IteractionState iteractionState = IteractionState.Idle;

    protected HOIScenario hoiScenario;
    protected AgentManager agentManager;

    protected UniformSampler randomsampler = new UniformSampler();

    protected bool isRightHandActive,
        isHoldingObject;

    [SerializeField]
    protected Transform targetObject;

    protected Vector3 targetPosition;

    public int maxAttemptsIteractionState = 3;
    protected int currentAttemptIteractionState = 0;

    protected virtual void Start()
    {
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        agentManager = hoiScenario.agentManager;
        HOIScenario.OnIterationStartEvent += OnIterationStart;
        HOIScenario.OnIterationEndEvent += OnIterationEnd;
    }

    public abstract void LogicUpdate();

    public virtual void OnIterationStart()
    {
        iteractionState = IteractionState.Idle;

        currentAttemptIteractionState = 0;
    }

    public virtual void OnIterationEnd()
    {
        iteractionState = IteractionState.Idle;
        StopAllCoroutines();
        ReleaseObject(targetObject);
    }

    protected IEnumerator TakeObjectRoutine()
    {
        // Setup
        agentManager.mxmAnimator.enabled = false;
        agentManager.AlignHandTargetsToAgent();
        agentManager.ToggleFBIKEffectorTargets(
            true,
            rightHand: isRightHandActive,
            leftHand: !isRightHandActive
        );

        Transform handGraspTransform = agentManager.GetHandGraspTransform(isRightHandActive);

        bool trajectoryGenerated = agentManager.graspTrajectoryGenerator.GenerateTrajectory(
            isRightHandActive,
            handGraspTransform.position,
            out Vector3[] trajectoryPoints
        );

        // Calculate trajectory
        if (!trajectoryGenerated)
        {
            hoiScenario.NextIteraction();
            yield break;
        }

        // Add some random delay before starting the movement to simulate reaction time variability
        randomsampler = new UniformSampler { range = new FloatRange(0.1f, 0.3f) };
        yield return new WaitForSeconds(randomsampler.Sample());

        // Move gaze to the target object with some random delay to simulate natural gaze behavior
        randomsampler = new UniformSampler { range = new FloatRange(0.7f, 1.3f) };
        agentManager.MoveGaze(targetObject.position, randomsampler.Sample());

        // Add some random delay after moving gaze to simulate natural movement timing
        randomsampler = new UniformSampler { range = new FloatRange(0.2f, 0.4f) };
        yield return new WaitForSeconds(randomsampler.Sample());

        // Add some random variability to the trajectory execution timing to simulate natural movement variability
        randomsampler = new UniformSampler { range = new FloatRange(0.8f, 1.4f) };
        yield return agentManager.graspTrajectoryExecutor.ExecuteTrajectory(
            isRightHandActive,
            trajectoryPoints,
            handFinalRotation: handGraspTransform.rotation,
            duration: randomsampler.Sample(),
            jointTargetsParent: handGraspTransform
        );

        TakeObject(targetObject, isRightHandActive);
        // Add some random delay after taking the object to simulate natural movement timing
        randomsampler = new UniformSampler { range = new FloatRange(0.2f, 0.4f) };
        yield return new WaitForSeconds(randomsampler.Sample());
        iteractionState = IteractionState.TakeFinished;
    }

    protected IEnumerator HoldObjectRoutine()
    {
        Quaternion handFinalRotation = isRightHandActive
            ? agentManager.rightHandTargetRestRotation
            : agentManager.leftHandTargetRestRotation;

        // Invert the trajectory points for holding
        Vector3[] trajectoryPoints = agentManager.graspTrajectoryGenerator.GetTrajectoryPoints();
        System.Array.Reverse(trajectoryPoints);
        agentManager.graspTrajectoryGenerator.SetTrajectoryPoints(trajectoryPoints);

        agentManager.RelaxGazeTarget();

        // Add some random variability to the trajectory execution timing to simulate natural movement variability
        randomsampler = new UniformSampler { range = new FloatRange(0.8f, 1.4f) };
        yield return agentManager.graspTrajectoryExecutor.ExecuteTrajectory(
            isRightHandActive,
            trajectoryPoints,
            handFinalRotation: handFinalRotation,
            duration: randomsampler.Sample()
        );

        agentManager.ToggleFBIKEffectorTargets(false);

        iteractionState = IteractionState.HoldFinished;
    }

    protected IEnumerator ReleaseObjectRoutine()
    {
        agentManager.mxmAnimator.enabled = false;
        agentManager.AlignHandTargetsToAgent();
        agentManager.ToggleFBIKEffectorTargets(
            true,
            rightHand: isRightHandActive,
            leftHand: !isRightHandActive
        );
        Quaternion handFinalRotation = isRightHandActive
            ? agentManager.rightHandTargetRestRotation
            : agentManager.leftHandTargetRestRotation;

        GraspControllerBase graspController = agentManager.GetGraspController(isRightHandActive);
        yield return StartCoroutine(
            graspController.ReleaseOnSurface(targetObject.gameObject, targetPosition)
        );
        Transform handGraspTransform = agentManager.GetHandGraspTransform(isRightHandActive);

        bool trajectoryGenerated = agentManager.graspTrajectoryGenerator.GenerateTrajectory(
            isRightHandActive,
            handGraspTransform.position,
            out Vector3[] trajectoryPoints
        );

        // Calculate trajectory
        if (!trajectoryGenerated)
        {
            hoiScenario.NextIteraction();
            yield break;
        }
        // Add some random delay before starting the movement to simulate reaction time variability
        randomsampler = new UniformSampler { range = new FloatRange(0.1f, 0.3f) };
        yield return new WaitForSeconds(randomsampler.Sample());

        // Move gaze to the target position with some random delay to simulate natural gaze behavior
        randomsampler = new UniformSampler { range = new FloatRange(0.7f, 1.3f) };
        agentManager.MoveGaze(targetObject.position, randomsampler.Sample());

        // Add some random delay after moving gaze to simulate natural movement timing
        randomsampler = new UniformSampler { range = new FloatRange(0.2f, 0.4f) };
        yield return new WaitForSeconds(randomsampler.Sample());
        // Add some random variability to the trajectory execution timing to simulate natural movement variability
        randomsampler = new UniformSampler { range = new FloatRange(0.8f, 1.4f) };
        yield return agentManager.graspTrajectoryExecutor.ExecuteTrajectory(
            isRightHandActive,
            trajectoryPoints,
            handFinalRotation: handGraspTransform.rotation,
            duration: randomsampler.Sample()
        );

        ReleaseObject(targetObject);
        graspController.hand.OpenHand();

        yield return new WaitForSeconds(0.1f);

        System.Array.Reverse(trajectoryPoints);
        agentManager.graspTrajectoryGenerator.SetTrajectoryPoints(trajectoryPoints);

        agentManager.RelaxGazeTarget();

        yield return agentManager.graspTrajectoryExecutor.ExecuteTrajectory(
            isRightHandActive,
            trajectoryPoints,
            handFinalRotation: handFinalRotation,
            duration: randomsampler.Sample(),
            jointTargetsParent: handGraspTransform
        );

        agentManager.ToggleFBIKEffectorTargets(false);

        iteractionState = IteractionState.Complete;
    }

    protected bool CheckIfThereIsAnObjectToInteract()
    {
        if (hoiScenario.currentActiveObjects.Count == 0)
        {
            Debug.LogWarning("No active objects available for interaction.");
            return false;
        }
        return true;
    }

    protected Transform GetRandomObject()
    {
        if (hoiScenario.currentActiveObjects.Count == 0)
        {
            Debug.LogWarning("No active objects available.");
            return null;
        }

        // Select a random object from the current active objects
        randomsampler.range = new FloatRange(0, hoiScenario.currentActiveObjects.Count);
        int randomIndex = (int)randomsampler.Sample();

        Transform randomObject = hoiScenario.currentActiveObjects[randomIndex].transform;

        return randomObject;
    }

    protected void TakeObject(Transform target, bool rightHand = true)
    {
        agentManager.TakeObject(target, rightHand);
        isHoldingObject = true;
    }

    protected void ReleaseObject(Transform target)
    {
        agentManager.ReleaseObject(target);
        isHoldingObject = false;
    }

    public bool IsObjectInHand(out bool isHolding, out string hand, out string objectName)
    {
        isHolding = isHoldingObject;
        hand = isRightHandActive ? "Hand_R" : "Hand_L";
        objectName = targetObject != null ? targetObject.name : "None";
        return true;
    }

    public virtual bool TryGetAction(out string actionName, out string targetName, out string hand)
    {
        actionName = iteractionState.ToString();
        targetName = targetObject != null ? targetObject.name : "None";
        hand = isRightHandActive ? "right" : "left";
        return true;
    }
}

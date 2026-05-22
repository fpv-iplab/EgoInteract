using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Perception.Randomization.Samplers;

public class TakeAndReleasePipeline : PipelineBase
{
    private UniformSampler uniformSampler;

    protected void Awake()
    {
        uniformSampler = new UniformSampler();
        uniformSampler.range = new FloatRange(0, 1);
    }

    protected override void Start()
    {
        base.Start();
        agentManager.DisableMxMAnimator();
    }

    public override void LogicUpdate()
    {
        if (currentAttemptIteractionState >= maxAttemptsIteractionState)
        {
            hoiScenario.NextIteraction();
            return;
        }

        switch (iteractionState)
        {
            case IteractionState.Idle:

                iteractionState = IteractionState.SearchingForTargetPosition;
                break;
            case IteractionState.SearchingForTargetPosition:
                if (!CheckIfThereIsAnObjectToInteract())
                {
                    hoiScenario.NextIteraction();
                    return;
                }
                targetObject = GetRandomObject();
                targetPosition = hoiScenario.surfaceDetector.GetClosestPointOnWalkableSurface(
                    targetObject.position,
                    2f,
                    out bool success
                );

                if (!success)
                {
                    currentAttemptIteractionState++;
                    break;
                }

                agentManager.TeleportAgent(targetPosition, agentManager.transform.rotation);
                iteractionState = IteractionState.ReadyToAlign;
                break;

            case IteractionState.ReadyToAlign:
                agentManager.AlignDirectlyToTarget(targetObject.position);
                iteractionState = !isHoldingObject
                    ? IteractionState.ReadyToTake
                    : IteractionState.ReadyToRelease;
                break;

            case IteractionState.ReadyToTake:
                // TODO: isRightHandActive selection logic

                isRightHandActive = uniformSampler.Sample() < 0.5f;
                //isRightHandActive = false; // Always use left hand for now
                GraspState graspState = agentManager.CheckHandGraspState(isRightHandActive);
                switch (graspState)
                {
                    case GraspState.Idle:
                        // Start the grasping process
                        agentManager.TryToGenerateGrasp(targetObject.gameObject, isRightHandActive);
                        break;
                    case GraspState.Failed:
                        // If failed, skip this iteraction
                        //hoiScenario.NextIteraction();
                        agentManager.TryToGenerateGrasp(targetObject.gameObject, isRightHandActive);
                        currentAttemptIteractionState++;
                        break;
                    case GraspState.Success:
                        // If successful, proceed to generate trajectory
                        hoiScenario.StartCapture();
                        StartCoroutine(TakeObjectRoutine());
                        iteractionState = IteractionState.TakingObject;
                        break;
                    default:
                        break;
                }
                break;

            case IteractionState.TakeFinished:
                iteractionState = IteractionState.ReadyToHold;
                break;

            case IteractionState.ReadyToHold:
                StartCoroutine(HoldObjectRoutine());
                iteractionState = IteractionState.HoldingObject;
                break;

            case IteractionState.HoldFinished:
                iteractionState = IteractionState.ReadyToRelease;
                break;

            case IteractionState.ReadyToRelease:

                targetPosition = hoiScenario.surfaceDetector.GetClosestPointOnObjectSurface(
                    targetObject.position,
                    2f,
                    out success
                );
                if (!success)
                {
                    currentAttemptIteractionState++;
                    break;
                }
                StartCoroutine(ReleaseObjectRoutine());
                iteractionState = IteractionState.ReleasingObject;
                break;

            case IteractionState.Complete:
                hoiScenario.NextIteraction();
                break;

            default:
                break;
        }
    }
}

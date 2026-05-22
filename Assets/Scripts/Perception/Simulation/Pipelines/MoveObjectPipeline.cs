using UnityEngine;

public class MoveObjectPipeline : PipelineBase
{
    public override void LogicUpdate()
    {
        if (currentAttemptIteractionState >= maxAttemptsIteractionState)
        {
            Debug.LogWarning("Max attempts reached in MoveObjectPipeline. Skipping iteration.");
            iteractionState = IteractionState.Failed;
        }

        try
        {
            switch (iteractionState)
            {
                case IteractionState.Idle:
                    iteractionState = IteractionState.SearchingForTargetPosition;
                    break;

                case IteractionState.SearchingForTargetPosition:
                    if (!isHoldingObject)
                    {
                        targetObject = GetRandomObject();
                        targetPosition = targetObject.position;
                        iteractionState = IteractionState.CorrectingAgentPosition;
                    }
                    else
                    {
                        targetPosition = hoiScenario.objectSurfacePlacer.GetRandomPositionForObject(
                            targetObject.gameObject,
                            out bool success,
                            requireNavMeshPath: true
                        );
                        if (!success)
                        {
                            iteractionState = IteractionState.Failed;
                            break;
                        }

                        iteractionState = IteractionState.ReadyToNavigate;
                    }

                    break;

                case IteractionState.CorrectingAgentPosition:

                    Vector3 newAgentPosition =
                        hoiScenario.navmeshPlacementRandomizer.GetRandomAgentPosition(
                            out bool found,
                            checkReachable: true,
                            destPoint: targetPosition
                        );

                    if (!found)
                    {
                        currentAttemptIteractionState++;
                        iteractionState = IteractionState.SearchingForTargetPosition;
                        break;
                    }
                    agentManager.TeleportAgent(newAgentPosition, agentManager.transform.rotation);
                    hoiScenario.scenarioState = HOIScenarioState.Record;

                    iteractionState = IteractionState.ReadyToNavigate;
                    break;

                case IteractionState.ReadyToNavigate:
                    agentManager.mxmAnimator.enabled = true;
                    agentManager.NavigateToTarget(targetPosition);
                    iteractionState = IteractionState.NavigatingToTarget;
                    break;

                case IteractionState.NavigatingToTarget:
                    if (agentManager.HasReachedDestination())
                        iteractionState = IteractionState.ReadyToAlign;
                    break;

                case IteractionState.ReadyToAlign:
                    agentManager.AlignAgentToTarget(targetPosition);
                    iteractionState = IteractionState.AligningToTarget;
                    break;

                case IteractionState.AligningToTarget:
                    if (agentManager.IsAgentAlignedWithTarget(targetPosition))
                        iteractionState = !isHoldingObject
                            ? IteractionState.ReadyToTake
                            : IteractionState.ReadyToRelease;
                    break;

                case IteractionState.ReadyToTake:
                    // TODO: isRightHandActive selection logic
                    isRightHandActive = true;

                    GraspState graspState = agentManager.CheckHandGraspState(isRightHandActive);
                    switch (graspState)
                    {
                        case GraspState.Idle:
                            // Start the grasping process
                            agentManager.TryToGenerateGrasp(
                                targetObject.gameObject,
                                isRightHandActive
                            );
                            break;
                        case GraspState.Failed:
                            // If failed, skip this iteraction
                            hoiScenario.NextIteraction();
                            break;
                        case GraspState.Success:
                            // If successful, proceed to generate trajectory
                            StartCoroutine(TakeObjectRoutine());
                            iteractionState = IteractionState.TakingObject;
                            break;
                        default:
                            break;
                    }
                    break;

                case IteractionState.ReadyToHold:
                    StartCoroutine(HoldObjectRoutine());
                    iteractionState = IteractionState.HoldingObject;
                    break;

                case IteractionState.ReadyToRelease:
                    StartCoroutine(ReleaseObjectRoutine());
                    iteractionState = IteractionState.ReleasingObject;
                    break;

                case IteractionState.Failed:
                    Debug.LogWarning("MoveObjectPipeline iteration failed.");
                    hoiScenario.NextIteraction();
                    break;

                case IteractionState.Complete:
                    hoiScenario.NextIteraction();
                    break;

                default:
                    break;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Skipped iteration in MoveObjectPipeline LogicUpdate: {e.Message}");
            hoiScenario.NextIteraction();
        }
    }
}

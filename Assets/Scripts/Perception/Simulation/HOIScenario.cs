using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.Randomization.Scenarios;

[RequireComponent(typeof(PerceptionUtils))]
[AddComponentMenu("Perception/Scenarios/HOI Scenario")]
public class HOIScenario : FixedLengthScenario
{
    public static event Action OnIterationEndEvent,
        OnIterationStartEvent;

    public HOIScenarioState scenarioState = HOIScenarioState.Idle;

    public bool saveRecordings = true;

    public bool disablePipelineLogic = false;

    public List<IRandomizer> customRandomizers = new List<IRandomizer>();

    public bool debugMode = false;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public SurfaceDetectorBase surfaceDetector;

    [HideInInspector]
    public ObjectSurfacePlacerBase objectSurfacePlacer;

    [HideInInspector]
    public AgentPositionRandomizer navmeshPlacementRandomizer;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public AgentManager agentManager;

    [HideInInspector]
    public List<GameObject> currentActiveObjects;

    private PerceptionCamera[] perceptionCameras;

    private PipelineBase currentPipeline;

    private void OnValidate()
    {
        if (agentManager == null)
            agentManager = FindAnyObjectByType<AgentManager>();

        if (agentManager != null)
            agentManager.SetDebugMode(debugMode);

        if (perceptionCameras == null || perceptionCameras.Length == 0)
            perceptionCameras = FindObjectsByType<PerceptionCamera>(FindObjectsSortMode.None);
    }

    protected override void OnAwake()
    {
        base.OnAwake();

        // resume if current simulation is different than 0
        if (currentIteration != 0)
        {
            SimulationState.sequenceId = currentIteration;
            SimulationState.dataCaptured = true;
        }

        scenarioState = HOIScenarioState.Idle;

        currentPipeline = GetComponent<PipelineBase>();

        foreach (var randomizer in randomizers)
        {
            if (!typeof(IRandomizer).IsAssignableFrom(randomizer.GetType()))
                continue;
            if (randomizer.enabled)
                customRandomizers.Add((IRandomizer)randomizer);
            if (randomizer is ObjectSurfacePlacerBase placer)
                objectSurfacePlacer = placer;
            if (randomizer is AgentPositionRandomizer navmeshRandomizer)
                navmeshPlacementRandomizer = navmeshRandomizer;
        }
    }

    protected override void OnIterationStart()
    {
        base.OnIterationStart();
        OnIterationStartEvent?.Invoke();
        scenarioState = HOIScenarioState.Idle;
        Debug.Log($"Iteraction Start: {currentIteration}");
    }

    protected override void OnIterationEnd()
    {
        base.OnIterationEnd();
        OnIterationEndEvent?.Invoke();
        scenarioState = HOIScenarioState.Idle;
        Debug.Log($"Interaction End: {currentIteration}");
    }

    public void StartCapture()
    {
        scenarioState = HOIScenarioState.Record;
    }

    public void NextIteraction()
    {
        scenarioState = HOIScenarioState.End;
    }

    public void EndCapture()
    {
        scenarioState = HOIScenarioState.NoRecord;
        Debug.Log("Capture ended.");
    }

    public bool AllCustomRandomizersReady()
    {
        bool ready = true;
        foreach (IRandomizer iCustomRandomizer in customRandomizers)
        {
            ready = ready && iCustomRandomizer.ready;
        }
        return ready;
    }

    protected override void OnUpdate()
    {
        if (!disablePipelineLogic && currentPipeline != null && AllCustomRandomizersReady())
            currentPipeline.LogicUpdate();

        if (saveRecordings && scenarioState == HOIScenarioState.Record)
        {
            foreach (PerceptionCamera camera in perceptionCameras)
            {
                if (camera.enabled && camera.isActiveAndEnabled)
                {
                    camera.RequestCapture();
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.N))
            NextIteraction();
    }

    public PipelineBase GetCurrentPipeline()
    {
        return currentPipeline;
    }

    protected override bool isIterationComplete => scenarioState == HOIScenarioState.End;

    internal float progressPercentage = 0f;
}

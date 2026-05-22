using System;
using UnityEngine;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.GroundTruth.DataModel;
using UnityEngine.Perception.Randomization.Scenarios;
using UnityEngine.Rendering;

public class ActionMetricLabeler : CameraLabeler
{
    public override string description => "Labels the current action for each captured frame";
    public override string labelerId => "action_metric_labeler";
    protected override bool supportsVisualization => false;

    MetricDefinition actionMetricDef;

    private PipelineBase pipeline;

    protected override void Setup()
    {
        HOIScenario hOIScenario = (HOIScenario)ScenarioBase.activeScenario;
        pipeline = hOIScenario.GetCurrentPipeline();
        actionMetricDef = new MetricDefinition(
            "ActionMetric",
            "actionMetric",
            "The current action for this captured frame"
        );
        DatasetCapture.RegisterMetric(actionMetricDef);
    }

    protected override void OnBeginRendering(ScriptableRenderContext scriptableRenderContext)
    {
        pipeline.TryGetAction(out string actionName, out string targetName, out string hand);
        var action_id = MapActionAndObjectToActionId(actionName, targetName);

        var metric = new GenericMetric(new[] { action_id, hand }, actionMetricDef);
        DatasetCapture.ReportMetric(actionMetricDef, metric);
    }

    private string MapActionAndObjectToActionId(string actionName, string targetName)
    {
        if (
            actionName == "Taking"
            || actionName == "TakeFinished"
            || actionName == "ReadyToHold"
            || actionName == "HoldingObject"
            || actionName == "HoldFinished"
        )
        {
            return $"action_1_{targetName}";
        }
        if (actionName == "ReleasingObject" || actionName == "ReleaseFinished")
        {
            return $"action_2_{targetName}";
        }
        return "action_0";

        /*
        // These are the "Take" states:
        // TakingObject, TakeFinished, ReadyToHold, HoldingObject, HoldFinished
        if (
            actionName == "Taking"
            || actionName == "TakeFinished"
            || actionName == "ReadyToHold"
            || actionName == "HoldingObject"
            || actionName == "HoldFinished"
        )
        {
            switch (targetName)
            {
                case "high_voltage_board":
                    return "action_3";
                case "welder_probe_tip":
                    return "action_19";
                case "low_voltage_board":
                    return "action_55";
                default:
                    return "action_0";
            }
        }
        // These are the "Release" states:
        // ReadyToRelease, ReleasingObject, ReleaseFinished
        if (actionName == "ReleasingObject" || actionName == "ReleaseFinished")
        {
            switch (targetName)
            {
                case "high_voltage_board":
                    return "action_4";
                case "low_voltage_board":
                    return "action_4";
                case "welder_probe_tip":
                    return "action_23";
                case "pliers_1":
                    return "action_22";
                case "pliers_2":
                    return "action_22";

                default:
                    return "action_0";
            }
        }

        return "action_0";
        */
    }
}

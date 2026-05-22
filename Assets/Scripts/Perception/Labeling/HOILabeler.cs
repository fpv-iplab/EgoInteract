using System;
using UnityEngine;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.GroundTruth.DataModel;
using UnityEngine.Perception.Randomization.Scenarios;
using UnityEngine.Rendering;

public class HOILabeler : CameraLabeler
{
    public override string description =>
        "Labeler for HOI data, the first value is whether there is an object in hand, the second value is the name of the object in hand (or 'none' if there is no object), and the third value is which hand is holding the object (or 'none' if there is no object)";

    public override string labelerId => "hoi_labeler";

    protected override bool supportsVisualization => false;

    MetricDefinition hoiMetricDef;

    private PipelineBase pipeline;

    protected override void Setup()
    {
        HOIScenario hOIScenario = (HOIScenario)ScenarioBase.activeScenario;
        pipeline = hOIScenario.GetCurrentPipeline();
        hoiMetricDef = new MetricDefinition(
            "HOIMetric",
            "hoiMetric",
            "The current state of the human-object interaction"
        );
        DatasetCapture.RegisterMetric(hoiMetricDef);
    }

    protected override void OnBeginRendering(ScriptableRenderContext scriptableRenderContext)
    {
        pipeline.IsObjectInHand(out bool isHoldingObject, out string objectName, out string hand);
        if (!isHoldingObject)
        {
            objectName = "none";
            hand = "none";
        }
        var metric = new GenericMetric(
            new[] { isHoldingObject.ToString(), objectName, hand },
            hoiMetricDef
        );
        DatasetCapture.ReportMetric(hoiMetricDef, metric);
    }
}

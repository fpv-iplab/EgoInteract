using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.GroundTruth.DataModel;
using UnityEngine.Perception.GroundTruth.Labelers;
using UnityEngine.Perception.GroundTruth.LabelManagement;

[Serializable]
public sealed class InstanceNameLabeler : CameraLabeler
{
    // Definisce cosa verrà scritto nel JSON
    struct NameEntry : IMessageProducer
    {
        public uint instanceId;
        public string instanceName;

        public NameEntry(uint id, string name)
        {
            instanceId = id;
            instanceName = name;
        }

        public void ToMessage(IMessageBuilder builder)
        {
            builder.AddUInt("instanceId", instanceId);
            builder.AddString("instanceName", instanceName);
        }
    }

    public override string labelerId => "InstanceNameLabeler";
    public override string description => "Salva il nome del GameObject per ogni Instance ID";
    protected override bool supportsVisualization => false;

    private MetricDefinition m_Definition;

    protected override void Setup()
    {
        // Registra la nuova metrica per il JSON
        m_Definition = new MetricDefinition(labelerId, description);
        DatasetCapture.RegisterMetric(m_Definition);

        // Si aggancia al calcolo degli oggetti visibili
        perceptionCamera.RenderedObjectInfosCalculated += OnObjectsCalculated;
    }

    void OnObjectsCalculated(
        int frameCount,
        Unity.Collections.NativeArray<RenderedObjectInfo> renderedObjectInfos,
        SceneHierarchyInformation hierarchyInfo
    )
    {
        var entries = new List<IMessageProducer>();
        // Trova TUTTI i componenti Labeling attivi nella scena in questo frame
        var allLabelings = UnityEngine.Object.FindObjectsByType<Labeling>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        // Per ogni oggetto visto dalla telecamera...
        for (int i = 0; i < renderedObjectInfos.Length; i++)
        {
            uint currentId = renderedObjectInfos[i].instanceId;

            // ...cerca quale Labeling ha esattamente questo ID
            foreach (var labeling in allLabelings)
            {
                if (labeling.instanceId == currentId)
                {
                    // Trovato! Salva l'ID e il nome dell'oggetto
                    entries.Add(new NameEntry(currentId, labeling.gameObject.name));
                    break;
                }
            }
        }

        // Scrive tutto nel file JSON
        if (entries.Count > 0)
        {
            var metric = perceptionCamera.SensorHandle.ReportMetricAsync(m_Definition);
            // Ora entries.ToArray() restituisce IMessageProducer[] e Unity è felice!
            metric.Report(
                new GenericMetric(entries.ToArray(), m_Definition, perceptionCamera.SensorHandle.Id)
            );
        }
    }
}

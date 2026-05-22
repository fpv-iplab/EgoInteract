using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;

[Serializable]
[AddRandomizerMenu("Perception/Agent Position Randomizer")]
public class AgentPositionRandomizer : Randomizer, IRandomizer
{
    public bool enablingRandomization = true;
    public bool rotateHuman = true;

    HOIScenario hoiScenario;

    [HideInInspector]
    public bool ready { get; set; }

    UniformSampler uniformSampler = new UniformSampler();

    protected override void OnAwake()
    {
        base.OnAwake();
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        uniformSampler.range = new FloatRange(0, 360);
    }

    protected override void OnUpdate()
    {
        base.OnUpdate();

        if (!enablingRandomization)
        {
            ready = true;
            return;
        }

        if (!ready && hoiScenario.surfaceDetector.IsBaked())
        {
            //Place Human
            Vector3 randomPoint;
            bool success;

            randomPoint = GetRandomAgentPosition(out success);

            // TODO: migliorare logica per check raggiungibilità
            if (!success)
            {
                throw new Exception("Impossibile trovare una posizione valida per l'agente.");
            }

            hoiScenario.agentManager.TeleportAgent(
                randomPoint,
                rotateHuman
                    ? Quaternion.Euler(uniformSampler.Sample() * Vector3.up)
                    : Quaternion.identity
            );
            ready = true;
        }
    }

    public Vector3 GetRandomAgentPosition(
        out bool success,
        bool checkReachable = false,
        Vector3 destPoint = default,
        int attempts = 20
    )
    {
        if (!checkReachable)
        {
            return hoiScenario.surfaceDetector.GetRandomPositionOnWalkableSurface(out success);
        }
        else
        {
            success = NavMeshUtility.GetClosetestPointOnNavMesh(
                hoiScenario.surfaceDetector.navMeshSurfaceWalkable,
                destPoint,
                out Vector3 destinationOnNavMesh,
                maxDistance: 1.0f
            );

            if (!success)
                return Vector3.zero;

            for (int i = 0; i < attempts; i++)
            {
                Vector3 randomPoint =
                    hoiScenario.surfaceDetector.GetRandomPositionOnWalkableSurface(out success);
                if (!success)
                    continue;

                if (hoiScenario.agentManager.CanAgentReachPoint(randomPoint, destinationOnNavMesh))
                {
                    success = true;
                    return randomPoint;
                }
            }
        }
        success = false;
        return Vector3.zero;
    }
}

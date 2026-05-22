using System;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Perception.Randomization.Samplers;

public class NavMeshUtility : MonoBehaviour
{
    public static Vector3 GetRandomNavMeshLocation(
        NavMeshSurface navMeshSurface,
        out bool success,
        int attempts = 20
    )
    {
        UniformSampler randomsampler = new UniformSampler(-1, 1);
        Vector3 randomPointInsideSphere;
        Vector3 randomPoint;

        int areaMask = 1 << navMeshSurface.defaultArea;

        for (int i = 0; i < attempts; i++)
        {
            randomPointInsideSphere = new Vector3(
                randomsampler.Sample(),
                randomsampler.Sample(),
                randomsampler.Sample()
            );
            // first get a random point inside a unit sphere
            randomPoint =
                navMeshSurface.center
                + Vector3.Scale(randomPointInsideSphere, navMeshSurface.size / 2);

            // then find the nearest point on the navmesh to that random point
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 20f, areaMask))
            {
                // then repeat the process to get a point near the first one
                randomPointInsideSphere = new Vector3(
                    randomsampler.Sample(),
                    randomsampler.Sample(),
                    randomsampler.Sample()
                );
                randomPoint =
                    hit.position
                    + Vector3.Scale(randomPointInsideSphere, new Vector3(0.3f, 0, 0.3f));
                randomPoint.y += 0.3f;

                if (NavMesh.SamplePosition(randomPoint, out hit, 2f, areaMask))
                {
                    success = true;
                    return hit.position;
                }
            }
        }
        success = false;
        return Vector3.zero;
    }

    public static Vector3 GetRandomPointFromNavMeshTriangulation(
        NavMeshTriangulation navMeshTriangulation,
        out bool success
    )
    {
        try
        {
            int triangleCount = navMeshTriangulation.indices.Length / 3;
            Vector3 point = Vector3.zero;
            success = false;

            // Pick a random triangle index
            UniformSampler uniformSampler = new UniformSampler(0, triangleCount - 1);

            int triangleIndex = (int)uniformSampler.Sample();

            // Indices for triangle vertices
            int i0 = navMeshTriangulation.indices[triangleIndex * 3];
            int i1 = navMeshTriangulation.indices[triangleIndex * 3 + 1];
            int i2 = navMeshTriangulation.indices[triangleIndex * 3 + 2];

            Vector3 v0 = navMeshTriangulation.vertices[i0];
            Vector3 v1 = navMeshTriangulation.vertices[i1];
            Vector3 v2 = navMeshTriangulation.vertices[i2];

            // Uniform barycentric sampling
            UniformSampler barycentricSampler = new UniformSampler(0, 1);
            float r1 = Mathf.Sqrt((float)barycentricSampler.Sample());
            float r2 = (float)barycentricSampler.Sample();

            point = (1 - r1) * v0 + r1 * (1 - r2) * v1 + r1 * r2 * v2;

            success = true;
            return point;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error in GetRandomPointFromNavMeshTriangulation: {e.Message}");
            success = false;
            return Vector3.zero;
        }
    }

    public static bool IsPointReachable(
        NavMeshSurface navMeshSurface,
        Vector3 point,
        float maxDistance = 1.0f
    )
    {
        int areaMask = 1 << navMeshSurface.defaultArea;
        return NavMesh.SamplePosition(point, out NavMeshHit hit, maxDistance, areaMask);
    }

    public static bool GetClosetestPointOnNavMesh(
        NavMeshSurface navMeshSurface,
        Vector3 point,
        out Vector3 closestPoint,
        float maxDistance = 1.0f
    )
    {
        int areaMask = 1 << navMeshSurface.defaultArea;
        bool found = NavMesh.SamplePosition(point, out NavMeshHit hit, maxDistance, areaMask);
        closestPoint = found ? hit.position : Vector3.zero;
        return found;
    }

    public static Vector3 GetClosestPointWithTriangulation(
        NavMeshTriangulation navMeshTriangulation,
        Vector3 targetPosition,
        float maxDistance,
        out bool success
    )
    {
        Vector3 closestPoint = Vector3.zero;
        float closestDistanceSqr = maxDistance * maxDistance;
        success = false;

        // Funzione helper per calcolare punto più vicino su triangolo
        Vector3 ClosestPointOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            // Implementa l'algoritmo per punto più vicino (es. Barycentric coordinates)
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            Vector3 ap = p - a;

            float d1 = Vector3.Dot(ab, ap);
            float d2 = Vector3.Dot(ac, ap);

            if (d1 <= 0f && d2 <= 0f)
                return a;

            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp);
            float d4 = Vector3.Dot(ac, bp);

            if (d3 >= 0f && d4 <= d3)
                return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f)
            {
                float v = d1 / (d1 - d3);
                return a + v * ab;
            }

            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp);
            float d6 = Vector3.Dot(ac, cp);

            if (d6 >= 0f && d5 <= d6)
                return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f)
            {
                float w = d2 / (d2 - d6);
                return a + w * ac;
            }

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f)
            {
                float w = (d4 - d3) / ((d4 - d3) + (d5 - d6));
                return b + w * (c - b);
            }

            // Punto dentro il triangolo
            float denom = 1f / (va + vb + vc);
            float v2 = vb * denom;
            float w2 = vc * denom;
            return a + ab * v2 + ac * w2;
        }

        for (int i = 0; i < navMeshTriangulation.indices.Length; i += 3)
        {
            Vector3 a = navMeshTriangulation.vertices[navMeshTriangulation.indices[i]];
            Vector3 b = navMeshTriangulation.vertices[navMeshTriangulation.indices[i + 1]];
            Vector3 c = navMeshTriangulation.vertices[navMeshTriangulation.indices[i + 2]];

            Vector3 point = ClosestPointOnTriangle(targetPosition, a, b, c);
            float distSqr = (targetPosition - point).sqrMagnitude;

            if (distSqr < closestDistanceSqr)
            {
                closestPoint = point;
                closestDistanceSqr = distSqr;
                success = true;
            }
        }

        return closestPoint;
    }

    /// <summary>
    /// Restituisce l'ID del NavMeshAgent dato il nome del tipo di agente. source: https://discussions.unity.com/t/how-do-i-get-the-int-value-of-a-navigation-agent-type/665551/3
    /// </summary>
    public static int? GetNavMeshAgentID(string name)
    {
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(index: i);
            if (name == NavMesh.GetSettingsNameFromID(agentTypeID: settings.agentTypeID))
            {
                return settings.agentTypeID;
            }
        }
        return null;
    }
}

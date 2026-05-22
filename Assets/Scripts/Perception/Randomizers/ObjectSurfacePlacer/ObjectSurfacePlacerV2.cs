using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

[Serializable]
[AddRandomizerMenu("Perception/Objects Surface Placer V2")]
public class ObjectSurfacePlacerV2 : ObjectSurfacePlacerBase
{
    public override Vector3 GetRandomPositionForObject(
        GameObject targetObject,
        out bool success,
        bool requireNavMeshPath = false
    )
    {
        ObjectBoundsInfo boundsInfo = targetObject.GetComponent<ObjectBoundsInfo>();
        Vector3 objectDimensions = boundsInfo.GetDimensions();
        float objectRadius = Mathf.Max(objectDimensions.x, objectDimensions.z) * 0.5f;

        for (int attempt = 0; attempt < settings.maxAttempts; attempt++)
        {
            Vector3 candidatePosition =
                hoiScenario.surfaceDetector.GetRandomPositionOnObjectSurface(out success);

            if (!success)
                continue;

            if (
                !NavMeshUtility.IsPointReachable(
                    hoiScenario.surfaceDetector.navMeshSurfaceWalkable,
                    candidatePosition,
                    settings.maxDistanceFromWalkable
                )
            )
                continue;

            success = NavMeshUtility.GetClosetestPointOnNavMesh(
                hoiScenario.surfaceDetector.navMeshSurfaceWalkable,
                candidatePosition,
                out Vector3 destinationOnNavMesh,
                maxDistance: 1.0f
            );

            if (!success)
                continue;

            if (
                requireNavMeshPath
                && !hoiScenario.agentManager.CanAgentReachPoint(
                    hoiScenario.agentManager.transform.position,
                    destinationOnNavMesh
                )
            )
                continue;

            if (IsPositionValidForObject(candidatePosition, objectDimensions, objectRadius))
            {
                // Remove any previously placed object with the same ID
                PlacedObject existingObject = placedObjectsThisIteration.Find(obj =>
                    obj.objectId == boundsInfo.GetInstanceID()
                );
                if (existingObject != null)
                {
                    placedObjectsThisIteration.Remove(existingObject);
                }

                // Aggiungi alla lista degli oggetti piazzati
                placedObjectsThisIteration.Add(
                    new PlacedObject(
                        candidatePosition,
                        objectDimensions,
                        boundsInfo.GetInstanceID()
                    )
                );
                success = true;
                return candidatePosition;
            }
        }
        success = false;
        return Vector3.zero;
    }

    private bool IsPositionValidForObject(
        Vector3 position,
        Vector3 objectDimensions,
        float objectRadius
    )
    {
        // Controlla distanza da altri oggetti già piazzati
        foreach (PlacedObject placedObj in placedObjectsThisIteration)
        {
            // Calcola distanza minima considerando entrambi i raggi
            float minDistance = (objectRadius + placedObj.radius) * settings.minDistanceMultiplier;

            if (Vector3.Distance(position, placedObj.position) < minDistance)
            {
                return false;
            }
        }

        // Controlla se l'oggetto è troppo vicino al bordo della superficie
        Bounds surfaceBounds = hoiScenario.surfaceDetector.surfaceBounds;
        float halfWidth = objectDimensions.x * 0.5f;
        float halfDepth = objectDimensions.z * 0.5f;
        if (
            position.x - halfWidth < surfaceBounds.min.x
            || position.x + halfWidth > surfaceBounds.max.x
            || position.z - halfDepth < surfaceBounds.min.z
            || position.z + halfDepth > surfaceBounds.max.z
        )
        {
            return false;
        }

        return true;
    }
}

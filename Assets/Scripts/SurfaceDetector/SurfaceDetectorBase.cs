using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public abstract class SurfaceDetectorBase : MonoBehaviour
{
    // Base functionality for surface detection
    [Tooltip("Disegna la superficie trovata nella scena (per debug)")]
    public bool debugMode = true;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public NavMeshSurface navMeshSurfaceWalkable;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public NavMeshSurface navMeshSurfaceObject;
    public Bounds surfaceBounds;

    public bool initFailed = false;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GameObject objectToPlace;

    public abstract void Init();
    public abstract void ClearSurface();

    public abstract Vector3 GetRandomPositionOnWalkableSurface(out bool success);

    public abstract Vector3 GetRandomPositionOnObjectSurface(out bool success);

    public virtual Vector3 GetClosestPointOnWalkableSurface(
        Vector3 targetPosition,
        float maxDistance,
        out bool success
    )
    {
        // Not implemented in base class
        Debug.LogWarning("GetClosestPointOnWalkableSurface not implemented.");
        success = false;
        return Vector3.zero;
    }

    public virtual Vector3 GetClosestPointOnObjectSurface(
        Vector3 targetPosition,
        float maxDistance,
        out bool success
    )
    {
        // Not implemented in base class
        Debug.LogWarning("GetClosestPointOnObjectSurface not implemented.");
        success = false;
        return Vector3.zero;
    }

    /// <summary>
    /// Verifica se il NavMesh è stato bakeato
    /// </summary>
    /// <returns></returns>
    /// <remarks>TODO: implementare correttamente la verifica del bake del NavMesh</remarks>
    public bool IsBaked()
    {
        return true;
    }
}

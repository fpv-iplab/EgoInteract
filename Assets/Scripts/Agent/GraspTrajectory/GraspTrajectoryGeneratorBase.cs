using UnityEngine;

public abstract class GraspTrajectoryGeneratorBase : MonoBehaviour
{
    public LayerMask obstacleLayerMask;
    protected AgentManager agentManager;

    protected Vector3[] _trajectoryPoints;

    public bool debugMode = false;

    protected Vector3 startPosition;

    protected void Awake()
    {
        agentManager = GetComponent<AgentManager>();
        HOIScenario.OnIterationEndEvent += OnIterationEnd;
    }

    /// <summary>
    /// Resets the trajectory points
    /// </summary>
    protected void OnIterationEnd()
    {
        _trajectoryPoints = null;
    }

    /// <summary>
    /// Preprocesses steps before generating the trajectory
    /// </summary>
    protected void PreprocessTrajectory(bool rightHand)
    {
        startPosition = agentManager.GetHandTarget(rightHand).transform.position;
    }

    public bool GenerateTrajectory(
        bool rightHand,
        Vector3 targetPosition,
        out Vector3[] trajectoryPoints
    )
    {
        PreprocessTrajectory(rightHand);
        GenerateTrajectoryImpl(rightHand, targetPosition, out trajectoryPoints);
        _trajectoryPoints = trajectoryPoints;
        bool success = PostprocessTrajectory(rightHand);
        return success;
    }

    protected abstract void GenerateTrajectoryImpl(
        bool rightHand,
        Vector3 targetPosition,
        out Vector3[] trajectoryPoints
    );

    protected bool PostprocessTrajectory(bool rightHand)
    {
        if (CheckTrajectoryCollision(out bool[] collisionResults))
        {
            if (debugMode)
            {
                Debug.LogWarning("Trajectory generation failed: collision detected.");
            }
            return false;
        }

        if (IsTrajectoryReachable(rightHand) == false)
        {
            if (debugMode)
            {
                Debug.LogWarning("Trajectory generation failed: trajectory not reachable.");
            }
            return false;
        }
        return true;
    }

    /// <summary>
    /// Gets the generated trajectory points
    /// </summary>
    /// <returns></returns>
    public Vector3[] GetTrajectoryPoints()
    {
        return _trajectoryPoints;
    }

    /// <summary>
    /// Sets the trajectory points
    /// </summary>
    /// <param name="trajectoryPoints"></param>
    public void SetTrajectoryPoints(Vector3[] trajectoryPoints)
    {
        _trajectoryPoints = trajectoryPoints;
    }

    /// <summary>
    /// Checks if the generated trajectory collides with any obstacles
    /// </summary>
    /// <param name="collisionResults"></param>
    /// <returns></returns>
    public bool CheckTrajectoryCollision(out bool[] collisionResults)
    {
        if (_trajectoryPoints == null || _trajectoryPoints.Length < 2)
        {
            collisionResults = null;
            return false;
        }

        collisionResults = new bool[_trajectoryPoints.Length - 1];
        for (int i = 0; i < _trajectoryPoints.Length - 1; i++)
        {
            collisionResults[i] = Physics.Linecast(
                _trajectoryPoints[i],
                _trajectoryPoints[i + 1],
                out RaycastHit hit,
                obstacleLayerMask
            );
        }

        // If any segment has a collision, return true
        foreach (bool collision in collisionResults)
        {
            if (collision)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Checks if the trajectory is reachable given the agent's arm length
    /// </summary>
    /// <param name="rightHand"></param>
    /// <returns></returns>
    public bool IsTrajectoryReachable(bool rightHand)
    {
        if (_trajectoryPoints == null || _trajectoryPoints.Length == 0)
            return false;

        Vector3 basePosition = rightHand
            ? agentManager.rightHand.transform.position
            : agentManager.leftHand.transform.position;

        float armLength = rightHand ? agentManager.rightArmLength : agentManager.leftArmLength;

        foreach (Vector3 trajPoint in _trajectoryPoints)
        {
            if (Vector3.Distance(basePosition, trajPoint) > armLength * 1.5f)
                return false;
        }
        return true;
    }

    protected void OnDrawGizmos()
    {
        if (!debugMode || _trajectoryPoints == null || _trajectoryPoints.Length == 0)
            return;

        // Execute only in play mode
        if (!Application.isPlaying)
            return;

        for (int i = 0; i < _trajectoryPoints.Length - 1; i++)
        {
            // if there is an obstacle between points, draw in red
            if (
                Physics.Linecast(
                    _trajectoryPoints[i],
                    _trajectoryPoints[i + 1],
                    out RaycastHit hit,
                    obstacleLayerMask
                )
            )
            {
                Gizmos.color = Color.red;
            }
            else
            {
                Gizmos.color = Color.green;
            }

            Gizmos.DrawSphere(_trajectoryPoints[i], 0.02f);
            Gizmos.DrawLine(_trajectoryPoints[i], _trajectoryPoints[i + 1]);
        }
        Gizmos.DrawSphere(_trajectoryPoints[_trajectoryPoints.Length - 1], 0.02f);

        // Draw a wire sphere at the start and end points a little bigger
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(_trajectoryPoints[0], 0.04f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(_trajectoryPoints[_trajectoryPoints.Length - 1], 0.04f);
    }
}

using UnityEngine;

/// <summary>
/// An implementation of GraspTrajectoryGeneratorBase that generates a simple linear trajectory
/// </summary>
public class GraspTrajectoryGenerator : GraspTrajectoryGeneratorBase
{
    public int trajectoryPointCount = 5;

    protected override void GenerateTrajectoryImpl(
        bool rightHand,
        Vector3 targetPosition,
        out Vector3[] trajectoryPoints
    )
    {
        // Implementation of trajectory generation logic
        trajectoryPoints = new Vector3[trajectoryPointCount];
        for (int i = 0; i < trajectoryPoints.Length; i++)
        {
            float t = (float)i / (trajectoryPoints.Length - 1);
            trajectoryPoints[i] = Vector3.Lerp(startPosition, targetPosition, t);
        }
    }
}

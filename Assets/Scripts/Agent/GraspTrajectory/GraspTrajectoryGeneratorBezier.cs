using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An implementation of GraspTrajectoryGeneratorBase that generates a Bezier curve trajectory
/// </summary>
public class GraspTrajectoryGeneratorBezier : GraspTrajectoryGeneratorBase
{
    public BezierSampleCount bezierSampleCount = BezierSampleCount.Medium;
    public float controlPointHeightOffset = 0.2f;

    [Range(0.1f, 2f)]
    public float controlPointExponent = 1f;

    protected override void GenerateTrajectoryImpl(
        bool rightHand,
        Vector3 targetPosition,
        out Vector3[] trajectoryPoints
    )
    {
        int bezierPointCount = (int)bezierSampleCount;
        Vector3[] controlPoints = CalculateControlPoints(
            startPosition,
            targetPosition,
            bezierPointCount,
            controlPointExponent
        );

        trajectoryPoints = new Vector3[bezierPointCount + 2];
        trajectoryPoints[0] = startPosition;
        trajectoryPoints[bezierPointCount + 1] = targetPosition;

        for (int i = 1; i <= bezierPointCount; i++)
        {
            float t = i / (float)(bezierPointCount + 1);
            trajectoryPoints[i] = DeCasteljau(controlPoints, t);
        }
    }

    private Vector3[] CalculateControlPoints(
        Vector3 start,
        Vector3 end,
        int controlPointCount,
        float exponent = 1f
    )
    {
        Vector3[] controlPoints = new Vector3[controlPointCount];

        for (int i = 0; i < controlPointCount; i++)
        {
            float linearT = i / (float)(controlPointCount - 1);
            float t = Mathf.Pow(linearT, exponent); // modifica la distribuzione di t

            controlPoints[i] =
                Vector3.Lerp(start, end, t)
                + Vector3.up * Mathf.Sin(t * Mathf.PI) * controlPointHeightOffset;
        }

        return controlPoints;
    }

    private Vector3 DeCasteljau(Vector3[] controlPoints, float t)
    {
        // Se c'è un solo punto, ritorna quel punto
        if (controlPoints.Length == 1)
            return controlPoints[0];

        // Lista temporanea per i punti interpolati di grado n-1
        List<Vector3> nextPoints = new List<Vector3>();

        // Interpola linearmente coppie di punti adiacenti
        for (int i = 0; i < controlPoints.Length - 1; i++)
        {
            Vector3 p0 = controlPoints[i];
            Vector3 p1 = controlPoints[i + 1];
            Vector3 interpolated = Vector3.Lerp(p0, p1, t); // interpolazione lineare
            nextPoints.Add(interpolated);
        }

        // Ricorsione con i nuovi punti
        return DeCasteljau(nextPoints.ToArray(), t);
    }
}

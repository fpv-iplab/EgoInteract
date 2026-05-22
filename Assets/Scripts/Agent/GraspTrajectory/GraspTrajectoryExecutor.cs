using System.Collections;
using UnityEngine;

/// <summary>
/// An implementation of GraspTrajectoryExecutorBase that executes a trajectory by moving the hand along the trajectory points
/// The velocity along the path is smoothed based on segment lengths
/// </summary>
public class GraspTrajectoryExecutor : GraspTrajectoryExecutorBase
{
    protected override IEnumerator ExecuteTrajectoryImpl(
        Vector3[] trajectoryPoints,
        Quaternion handFinalRotation,
        float duration,
        Transform jointsTargetsParent = null
    )
    {
        float elapsedTime = 0f;
        float[] segmentLengths = CalculateSegmentLengths(trajectoryPoints, out float totalLength);

        while (elapsedTime < duration)
        {
            // 1. Lineare base
            float linearT = elapsedTime / duration;

            // 2. Applica una curva di Easing per rendere il movimento "morbido" ai bordi
            float smoothT = Mathf.SmoothStep(0f, 1f, linearT);

            // Usa smoothT invece di t per calcolare la distanza
            float distanceAlongPath = smoothT * totalLength;

            float accumulated = 0f;
            int currentSegment = 0;

            // 3. SICUREZZA: Assicurati che currentSegment non superi mai il numero di segmenti disponibili
            while (
                currentSegment < segmentLengths.Length - 1
                && accumulated + segmentLengths[currentSegment] < distanceAlongPath
            )
            {
                accumulated += segmentLengths[currentSegment];
                currentSegment++;
            }

            // Calcola il t locale del segmento
            float segmentT = (distanceAlongPath - accumulated) / segmentLengths[currentSegment];

            // Se per caso segmentLengths è 0 (punti sovrapposti), evita il NaN
            if (float.IsNaN(segmentT))
                segmentT = 1f;

            handTarget.position = Vector3.Lerp(
                trajectoryPoints[currentSegment],
                trajectoryPoints[currentSegment + 1],
                segmentT
            );

            // Applica l'easing anche alla rotazione e ai giunti
            handTarget.rotation = Quaternion.Slerp(handStartRotation, handFinalRotation, smoothT);

            if (jointsTargetsParent != null)
                UpdateJointRotations(smoothT); // Passa smoothT per sincronizzare dita e traiettoria

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        handTarget.position = trajectoryPoints[trajectoryPoints.Length - 1];
        handTarget.rotation = handFinalRotation;
        if (jointsTargetsParent != null)
            UpdateJointRotations(1f); // Assicurati che le dita arrivino in fondo
    }

    private float[] CalculateSegmentLengths(Vector3[] points, out float totalLength)
    {
        float[] segmentLengths = new float[points.Length - 1];
        for (int i = 0; i < points.Length - 1; i++)
        {
            segmentLengths[i] = Vector3.Distance(points[i], points[i + 1]);
        }
        totalLength = 0f;
        foreach (float length in segmentLengths)
        {
            totalLength += length;
        }
        return segmentLengths;
    }
}

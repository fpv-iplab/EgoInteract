using System.Collections.Generic;
using UnityEngine;

// Struttura per restituire posizione e rotazione insieme
[System.Serializable]
public struct TransformResult
{
    public Vector3 position;
    public Quaternion rotation;

    public TransformResult(Vector3 pos, Quaternion rot)
    {
        position = pos;
        rotation = rot;
    }
}

public static class TransformUtils
{
    // Funzione principale: calcola la nuova posizione e rotazione mantenendo la relazione relativa
    public static TransformResult CalculateRelativeTransform(
        Vector3 p1,
        Quaternion r1, // Posizione e rotazione originale di riferimento
        Vector3 p2,
        Quaternion r2, // Posizione e rotazione originale dell'oggetto da trasformare
        Vector3 p3,
        Quaternion r3
    ) // Nuova posizione e rotazione di riferimento
    {
        // Calcola la relazione relativa nell'assetto originale
        Vector3 relativePosition = Quaternion.Inverse(r1) * (p2 - p1);
        Quaternion relativeRotation = Quaternion.Inverse(r1) * r2;

        // Applica la relazione relativa al nuovo assetto
        Vector3 newPosition = p3 + (r3 * relativePosition);
        Quaternion newRotation = r3 * relativeRotation;

        return new TransformResult(newPosition, newRotation);
    }

    // Versione con out parameters se preferisci
    public static void CalculateRelativeTransform(
        Vector3 p1,
        Quaternion r1,
        Vector3 p2,
        Quaternion r2,
        Vector3 p3,
        Quaternion r3,
        out Vector3 newPosition,
        out Quaternion newRotation
    )
    {
        Vector3 relativePosition = Quaternion.Inverse(r1) * (p2 - p1);
        Quaternion relativeRotation = Quaternion.Inverse(r1) * r2;

        newPosition = p3 + (r3 * relativePosition);
        newRotation = r3 * relativeRotation;
    }

    // Metodo statico per trasformare più oggetti mantenendo le relazioni relative
    public static void TransformRelativeObjects(
        Vector3 originalRefPos,
        Quaternion originalRefRot,
        Vector3 newRefPos,
        Quaternion newRefRot,
        Transform[] objectsToTransform
    )
    {
        // Salva le posizioni e rotazioni relative originali
        Vector3[] relativePositions = new Vector3[objectsToTransform.Length];
        Quaternion[] relativeRotations = new Quaternion[objectsToTransform.Length];

        for (int i = 0; i < objectsToTransform.Length; i++)
        {
            Vector3 diff = objectsToTransform[i].position - originalRefPos;
            relativePositions[i] = Quaternion.Inverse(originalRefRot) * diff;
            relativeRotations[i] =
                Quaternion.Inverse(originalRefRot) * objectsToTransform[i].rotation;
        }

        // Applica le nuove trasformazioni
        for (int i = 0; i < objectsToTransform.Length; i++)
        {
            objectsToTransform[i].position = newRefPos + (newRefRot * relativePositions[i]);
            objectsToTransform[i].rotation = newRefRot * relativeRotations[i];
        }
    }

    public static Quaternion QuatFromRodrigues(float rodX, float rodY, float rodZ)
    {
        // Local joint coordinate systems
        //   SMPL-X: X-Right, Y-Up, Z-Back, Right-handed
        //   Unity:  X-Left,  Y-Up, Z-Back, Left-handed
        Vector3 axis = new Vector3(-rodX, rodY, rodZ);
        float angle_deg = -axis.magnitude * Mathf.Rad2Deg;
        Vector3.Normalize(axis);

        Quaternion quat = Quaternion.AngleAxis(angle_deg, axis);

        return quat;
    }

    // Normalizza gli angoli di Eulero nel range -180 a 180
    public static Vector3 NormalizeEulerAngles(Vector3 eulerAngles)
    {
        return new Vector3(
            NormalizeAngle(eulerAngles.x),
            NormalizeAngle(eulerAngles.y),
            NormalizeAngle(eulerAngles.z)
        );
    }

    public static float NormalizeAngle(float angle)
    {
        while (angle > 180f)
            angle -= 360f;
        while (angle < -180f)
            angle += 360f;
        return angle;
    }

    public static void CopyTransformHierarchy(Transform source, Transform target)
    {
        if (source == null || target == null)
            return;

        // Copia trasformazioni locali
        target.position = source.position;
        target.rotation = source.rotation;

        // Copia nei figli corrispondenti per nome
        foreach (Transform sourceChild in source)
        {
            Transform targetChild = target.Find(sourceChild.name);
            if (targetChild != null)
            {
                CopyTransformHierarchy(sourceChild, targetChild);
            }
        }
    }

    public static Bounds CalculateBounds(GameObject gameObject)
    {
        MeshFilter mf = gameObject.GetComponent<MeshFilter>();
        MeshFilter[] mfChildren = gameObject.GetComponentsInChildren<MeshFilter>();
        List<MeshFilter> meshFilterList = new List<MeshFilter>();

        if (mf == null && (mfChildren == null || mfChildren.Length == 0))
        {
            Debug.LogWarning("Nessun MeshFilter trovato su " + gameObject.name);
            return new Bounds();
        }

        if (mf != null)
            meshFilterList.Add(mf);
        if (mfChildren != null && mfChildren.Length > 0)
            meshFilterList.AddRange(mfChildren);

        MeshFilter[] meshFilters = meshFilterList.ToArray();

        CombineInstance[] combine = new CombineInstance[meshFilters.Length];
        for (int i = 0; i < meshFilters.Length; i++)
        {
            combine[i].mesh = meshFilters[i].sharedMesh;
            combine[i].transform = meshFilters[i].transform.localToWorldMatrix;
        }
        Mesh mesh = new Mesh();
        mesh.CombineMeshes(combine);

        return mesh.bounds;
    }
}

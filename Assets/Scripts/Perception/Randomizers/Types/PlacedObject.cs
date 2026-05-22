using System;
using UnityEngine;

[Serializable]
public class PlacedObject
{
    public Vector3 position;
    public Vector3 dimensions;
    public float radius;

    public int objectId;

    public int surfaceId = -1;

    public PlacedObject(Vector3 pos, Vector3 dims, int id, int surfId = -1)
    {
        position = pos;
        dimensions = dims;
        radius = Mathf.Max(dims.x, dims.z) * 0.5f;
        objectId = id;
        surfaceId = surfId;
    }
}

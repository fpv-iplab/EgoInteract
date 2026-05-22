using UnityEngine;

public class ObjectBoundsInfo : MonoBehaviour
{
    [Header("Object Info")]
    [SerializeField]
    private Vector3 dimensions;

    [SerializeField]
    private Vector3 lowestPointWorld,
        topestPointWorld;

    [SerializeField]
    private float objectHeight;

    private Bounds bounds;
    private Renderer[] renderers;

    [Header("Debug")]
    public bool debugMode = false;

    void Start()
    {
        CalculateBounds();
    }

    public void CalculateBounds()
    {
        //bounds = GetTotalBounds();
        bounds = GetOptimizedMeshBounds(5); // Campiona ogni 5° vertice

        dimensions = bounds.size;
        lowestPointWorld = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        topestPointWorld = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        objectHeight = bounds.size.y;
    }

    public Bounds GetOptimizedMeshBounds(int sampleStep = 1)
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        SkinnedMeshRenderer[] skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();

        if (meshFilters.Length == 0 && skinnedRenderers.Length == 0)
            return GetTotalBounds();

        bool boundsInitialized = false;
        Bounds combinedBounds = new Bounds();

        // Processa MeshFilter con sampling
        foreach (var meshFilter in meshFilters)
        {
            if (meshFilter.sharedMesh != null)
            {
                Bounds meshBounds = GetSampledMeshBounds(
                    meshFilter.sharedMesh,
                    meshFilter.transform,
                    sampleStep
                );

                if (!boundsInitialized)
                {
                    combinedBounds = meshBounds;
                    boundsInitialized = true;
                }
                else
                {
                    combinedBounds.Encapsulate(meshBounds);
                }
            }
        }

        return combinedBounds;
    }

    private Bounds GetSampledMeshBounds(Mesh mesh, Transform meshTransform, int step)
    {
        Vector3[] vertices = mesh.vertices;

        if (vertices.Length == 0)
            return new Bounds();

        Vector3 firstVertex = meshTransform.TransformPoint(vertices[0]);
        Vector3 min = firstVertex;
        Vector3 max = firstVertex;

        // Campiona solo ogni 'step' vertici per performance
        for (int i = step; i < vertices.Length; i += step)
        {
            Vector3 worldVertex = meshTransform.TransformPoint(vertices[i]);

            min.x = Mathf.Min(min.x, worldVertex.x);
            min.y = Mathf.Min(min.y, worldVertex.y);
            min.z = Mathf.Min(min.z, worldVertex.z);

            max.x = Mathf.Max(max.x, worldVertex.x);
            max.y = Mathf.Max(max.y, worldVertex.y);
            max.z = Mathf.Max(max.z, worldVertex.z);
        }

        Bounds bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    private Bounds GetTotalBounds()
    {
        // Try with Renderers first
        renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds totalBounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                totalBounds.Encapsulate(renderer.bounds);
            }
            return totalBounds;
        }

        // Fallback: use Transform only
        return new Bounds(transform.position, Vector3.one);
    }

    public void SetPositionAtBase(Vector3 position)
    {
        // Move the object so that its lowest point aligns with the given position
        CalculateBounds();
        Vector3 offset = transform.position - lowestPointWorld;
        transform.position = position + offset;
    }

    public void SetPositionAtTop(Vector3 position)
    {
        // Move the object so that its top point aligns with the given position
        CalculateBounds();
        Vector3 offset = topestPointWorld - transform.position;
        transform.position = position + offset;
    }

    // Utility methods
    public Vector3 GetPositionAtBase(Vector3 position)
    {
        // Calculate the position at the base of the object
        CalculateBounds();
        Vector3 offset = transform.position - lowestPointWorld;
        return position + offset;
    }

    /// <summary>
    /// Returns the top point of the object in world coordinates.
    /// </summary>
    /// <returns></returns>
    public Vector3 GetTopPosition()
    {
        // Calculate the position at the top of the object
        CalculateBounds();
        return topestPointWorld;
    }

    /// <summary>
    /// Returns the lowest point of the object in world coordinates.
    /// </summary>
    /// <returns></returns>
    public Vector3 GetLowestPosition()
    {
        CalculateBounds();
        return lowestPointWorld;
    }

    public Vector3 GetDimensions()
    {
        CalculateBounds();
        return dimensions;
    }

    /// <summary>
    /// Sets the pivot point of the object to the specified world position.
    /// </summary>
    /// <param name="pivotPoint"></param>
    public void SetPivot(Vector3 pivotPoint)
    {
        // set pivot and move the children in modo tale che il local point sia 0,0,0
        Vector3 offset = transform.position - pivotPoint;
        transform.position = pivotPoint;
        foreach (Transform child in transform)
        {
            child.position += offset;
        }
    }

    // Visualize bounds in editor
    void OnDrawGizmosSelected()
    {
        if (!debugMode)
            return;
        if (bounds.size != Vector3.zero)
        {
            // Draw bounding box
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(bounds.center, bounds.size);

            // Draw lowest point
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(lowestPointWorld, 0.01f);

            // Draw line from center to lowest point
            Gizmos.color = Color.green;
            Gizmos.DrawLine(bounds.center, lowestPointWorld);
        }
    }
}

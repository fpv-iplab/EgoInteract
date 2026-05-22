using UnityEngine;

public class SurfaceDetector : SurfaceDetectorBase
{
    public override void ClearSurface()
    {
        throw new System.NotImplementedException();
    }

    public override Vector3 GetRandomPositionOnObjectSurface(out bool success)
    {
        throw new System.NotImplementedException();
    }

    public override Vector3 GetRandomPositionOnWalkableSurface(out bool success)
    {
        throw new System.NotImplementedException();
    }

    public override void Init()
    {
        throw new System.NotImplementedException();
    }
    /*
    [Tooltip("Tolleranza angolare per considerare il triangolo 'piano orizzontale' (in gradi)")]
    public float maxAngleFromUp = 10f;

    [Tooltip("Considera solo la superficie più alta trovata")]
    public bool onlyTopSurface = true;

    [Tooltip("Disegna la superficie trovata nella scena (per debug)")]
    public bool draw = true;

    [Tooltip("Tolleranza per considerare triangoli alla stessa altezza (in metri)")]
    public float heightTolerance = 0.05f;

    [SerializeField, HideInInspector]
    private List<Vector3> surfaceVertices = new List<Vector3>();

    void Start()
    {
        Init();
    }

    public override void Init()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf == null)
        {
            Debug.LogWarning("MeshFilter non trovato su " + gameObject.name);
            return;
        }

        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            Debug.LogWarning("Mesh non trovata su " + gameObject.name);
            return;
        }

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        List<Vector3> candidateVertices = new List<Vector3>();
        List<float> triangleHeights = new List<float>();

        // Prima passata: trova tutti i triangoli orizzontali
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 v0 = vertices[triangles[i]];
            Vector3 v1 = vertices[triangles[i + 1]];
            Vector3 v2 = vertices[triangles[i + 2]];

            Vector3 localNormal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
            // Trasforma la normale in coordinate mondo
            Vector3 worldNormal = transform.TransformDirection(localNormal);
            float angle = Vector3.Angle(worldNormal, Vector3.up);

            if (angle <= maxAngleFromUp)
            {
                // Trasforma i vertici in coordinate mondo per calcolare l'altezza corretta
                Vector3 worldV0 = transform.TransformPoint(v0);
                Vector3 worldV1 = transform.TransformPoint(v1);
                Vector3 worldV2 = transform.TransformPoint(v2);

                // Calcola l'altezza media del triangolo in coordinate mondo
                float avgHeight = (worldV0.y + worldV1.y + worldV2.y) / 3f;

                candidateVertices.Add(v0);
                candidateVertices.Add(v1);
                candidateVertices.Add(v2);
                triangleHeights.Add(avgHeight);
            }
        }

        // Se vogliamo solo la superficie più alta, creiamo un piano 2D
        if (onlyTopSurface && triangleHeights.Count > 0)
        {
            float maxHeight = Mathf.Max(triangleHeights.ToArray());

            // Trova tutti i punti alla stessa altezza (entro la tolleranza)
            List<Vector3> topSurfacePoints = new List<Vector3>();
            for (int i = 0; i < triangleHeights.Count; i++)
            {
                if (Mathf.Abs(triangleHeights[i] - maxHeight) <= heightTolerance)
                {
                    int vertexIndex = i * 3;
                    // Trasforma in coordinate mondo
                    topSurfacePoints.Add(transform.TransformPoint(candidateVertices[vertexIndex]));
                    topSurfacePoints.Add(
                        transform.TransformPoint(candidateVertices[vertexIndex + 1])
                    );
                    topSurfacePoints.Add(
                        transform.TransformPoint(candidateVertices[vertexIndex + 2])
                    );
                }
            }

            // Crea un piano rettangolare dai bounds di questi punti
            if (topSurfacePoints.Count > 0)
            {
                Bounds topBounds = CalculateBounds(topSurfacePoints);

                // Crea i 4 vertici del rettangolo alla massima altezza trovata
                surfaceVertices.Clear();
                Vector3 center = topBounds.center;
                Vector3 size = topBounds.size;

                // Assicurati che il piano sia all'altezza corretta
                center.y = maxHeight;

                Vector3 corner1 = new Vector3(
                    center.x - size.x / 2,
                    center.y,
                    center.z - size.z / 2
                );
                Vector3 corner2 = new Vector3(
                    center.x + size.x / 2,
                    center.y,
                    center.z - size.z / 2
                );
                Vector3 corner3 = new Vector3(
                    center.x + size.x / 2,
                    center.y,
                    center.z + size.z / 2
                );
                Vector3 corner4 = new Vector3(
                    center.x - size.x / 2,
                    center.y,
                    center.z + size.z / 2
                );

                // Crea due triangoli per formare il rettangolo
                // Triangolo 1
                surfaceVertices.Add(corner1);
                surfaceVertices.Add(corner2);
                surfaceVertices.Add(corner3);

                // Triangolo 2
                surfaceVertices.Add(corner1);
                surfaceVertices.Add(corner3);
                surfaceVertices.Add(corner4);
            }
        }
        else
        {
            surfaceVertices.Clear();
            // Trasforma tutti i vertici candidati in coordinate mondo
            for (int i = 0; i < candidateVertices.Count; i++)
            {
                surfaceVertices.Add(transform.TransformPoint(candidateVertices[i]));
            }
        }

        // Calcola i bounds della superficie
        if (surfaceVertices.Count > 0)
        {
            surfaceBounds = CalculateBounds(surfaceVertices);
        }
        else
        {
            Debug.LogWarning("Nessuna superficie orizzontale trovata con la tolleranza data.");
        }
    }

    public override void ClearSurface()
    {
        surfaceVertices.Clear();
        surfaceBounds = new Bounds();
        Debug.Log("Superficie pulita.");
    }

    Bounds CalculateBounds(List<Vector3> points)
    {
        if (points.Count == 0)
            return new Bounds();

        Vector3 min = points[0];
        Vector3 max = points[0];

        foreach (var p in points)
        {
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }

        Bounds bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    /// <summary>
    /// Non implementato
    /// </summary>
    /// <returns></returns>
    public override Vector3 GetRandomPositionOnWalkableSurface()
    {
        throw new System.NotImplementedException();
    }

    // Metodo per ottenere una posizione casuale sulla superficie del tavolo
    public override Vector3 GetRandomPositionOnObjectSurface(out bool success)
    {
        if (surfaceVertices.Count == 0)
        {
            Debug.LogWarning("Nessuna superficie disponibile");
            success = false;
            return transform.position;
        }

        // Prendi un triangolo casuale
        int triangleIndex = Random.Range(0, surfaceVertices.Count / 3) * 3;
        Vector3 v0 = surfaceVertices[triangleIndex];
        Vector3 v1 = surfaceVertices[triangleIndex + 1];
        Vector3 v2 = surfaceVertices[triangleIndex + 2];

        // Genera coordinate baricentriche casuali
        float r1 = Random.Range(0f, 1f);
        float r2 = Random.Range(0f, 1f);

        if (r1 + r2 > 1f)
        {
            r1 = 1f - r1;
            r2 = 1f - r2;
        }

        // Calcola il punto sul triangolo
        success = true;
        return v0 + r1 * (v1 - v0) + r2 * (v2 - v0);
    }

    // Metodo per controllare se una posizione è valida sulla superficie
    public bool IsValidPositionOnSurface(Vector3 position, float tolerance = 0.1f)
    {
        if (surfaceVertices.Count == 0)
            return false;

        // Controlla se il punto è dentro i bounds con tolleranza
        Bounds expandedBounds = surfaceBounds;
        expandedBounds.Expand(tolerance * 2);

        if (!expandedBounds.Contains(position))
            return false;

        // Controlla la distanza dalla superficie più vicina
        float minDistance = float.MaxValue;
        for (int i = 0; i < surfaceVertices.Count; i += 3)
        {
            Vector3 v0 = surfaceVertices[i];
            Vector3 v1 = surfaceVertices[i + 1];
            Vector3 v2 = surfaceVertices[i + 2];

            Vector3 closestPoint = ClosestPointOnTriangle(position, v0, v1, v2);
            float distance = Vector3.Distance(position, closestPoint);
            minDistance = Mathf.Min(minDistance, distance);
        }

        return minDistance <= tolerance;
    }

    // Metodo per proiettare un punto sulla superficie del tavolo
    public Vector3 ProjectPointOnSurface(Vector3 point)
    {
        if (surfaceVertices.Count == 0)
            return point;

        Vector3 closestPoint = surfaceVertices[0];
        float minDistance = float.MaxValue;

        for (int i = 0; i < surfaceVertices.Count; i += 3)
        {
            Vector3 v0 = surfaceVertices[i];
            Vector3 v1 = surfaceVertices[i + 1];
            Vector3 v2 = surfaceVertices[i + 2];

            Vector3 projectedPoint = ClosestPointOnTriangle(point, v0, v1, v2);
            float distance = Vector3.Distance(point, projectedPoint);

            if (distance < minDistance)
            {
                minDistance = distance;
                closestPoint = projectedPoint;
            }
        }

        return closestPoint;
    }

    private Vector3 ClosestPointOnTriangle(Vector3 point, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a;
        Vector3 ac = c - a;
        Vector3 ap = point - a;

        float d1 = Vector3.Dot(ab, ap);
        float d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f)
            return a;

        Vector3 bp = point - b;
        float d3 = Vector3.Dot(ab, bp);
        float d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3)
            return b;

        Vector3 cp = point - c;
        float d5 = Vector3.Dot(ab, cp);
        float d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6)
            return c;

        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f)
        {
            float v = d1 / (d1 - d3);
            return a + v * ab;
        }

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

        float denom = 1f / (va + vb + vc);
        float v2 = vb * denom;
        float w2 = vc * denom;
        return a + ab * v2 + ac * w2;
    }

    // Proprietà pubbliche per accedere ai dati
    public Bounds SurfaceBounds => surfaceBounds;
    public List<Vector3> SurfaceVertices => new List<Vector3>(surfaceVertices);
    public int TriangleCount => surfaceVertices.Count / 3;

    void OnDrawGizmosSelected()
    {
        if (!draw)
            return;

        if (surfaceVertices == null || surfaceVertices.Count == 0)
            return;

        // Disegna i bounds della superficie
        Gizmos.color = Color.red;
        Gizmos.DrawCube(surfaceBounds.center, surfaceBounds.size);
    }
    */
}

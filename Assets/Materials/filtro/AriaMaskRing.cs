using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class AriaMaskRing : MonoBehaviour
{
    [Range(0.01f, 0.5f)]
    public float innerRadius = 0.45f; // <- stesso valore del tuo mask_radius
    public float outerRadius = 1.0f; // copre tutta l'area fuori dal cerchio
    public int segments = 128; // smoothness del cerchio

    void Start() => GetComponent<MeshFilter>().mesh = BuildRingMesh();

#if UNITY_EDITOR
    void OnValidate()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf)
            mf.sharedMesh = BuildRingMesh();
    }
#endif

    Mesh BuildRingMesh()
    {
        var mesh = new Mesh();
        mesh.name = "AriaMaskRing";

        int vertCount = segments * 2;
        var verts = new Vector3[vertCount];
        var uvs = new Vector2[vertCount];
        var tris = new int[segments * 6];

        for (int i = 0; i < segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            // Vertice interno (bordo del buco)
            verts[i * 2] = new Vector3(cos * innerRadius, sin * innerRadius, 0f);
            uvs[i * 2] = new Vector2(cos * innerRadius + 0.5f, sin * innerRadius + 0.5f);

            // Vertice esterno
            verts[i * 2 + 1] = new Vector3(cos * outerRadius, sin * outerRadius, 0f);
            uvs[i * 2 + 1] = new Vector2(cos * outerRadius + 0.5f, sin * outerRadius + 0.5f);

            // Triangoli (quad tra anello interno ed esterno)
            int next = (i + 1) % segments;
            int ti = i * 6;
            tris[ti] = i * 2;
            tris[ti + 1] = next * 2;
            tris[ti + 2] = i * 2 + 1;
            tris[ti + 3] = next * 2;
            tris[ti + 4] = next * 2 + 1;
            tris[ti + 5] = i * 2 + 1;
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

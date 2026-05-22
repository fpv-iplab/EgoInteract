using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshModifierVolume))]
public class SurfaceDetectorV2 : SurfaceDetectorBase
{
    [Tooltip("Target height in metri per il piano orizzontale")]
    public float targetHeight = 0.8f;

    [Tooltip("Tolleranza per considerare triangoli alla stessa altezza (in metri)")]
    public float heightTolerance = 0.4f;

    /// <summary>
    /// Calcola la superficie orizzontale del tavolo
    /// </summary>
    public override void Init()
    {
        ClearSurface();

        surfaceBounds = CalculateBounds();

        // add new navmesh surfaces
        navMeshSurfaceWalkable = this.AddComponent<NavMeshSurface>();
        navMeshSurfaceObject = this.AddComponent<NavMeshSurface>();
        NavMeshModifierVolume navMeshModifierVolume = this.GetComponent<NavMeshModifierVolume>();

        navMeshSurfaceWalkable.agentTypeID = 0; // Walkable
        navMeshSurfaceObject.agentTypeID = NavMeshUtility.GetNavMeshAgentID("Object Agent") ?? 0; // Object

        navMeshSurfaceWalkable.defaultArea = 0; // Walkable
        navMeshSurfaceObject.defaultArea = 3; // Object

        navMeshSurfaceObject.collectObjects = CollectObjects.Volume;
        navMeshSurfaceObject.size = new Vector3(
            surfaceBounds.size.x,
            heightTolerance,
            surfaceBounds.size.z
        );

        navMeshSurfaceObject.center = new Vector3(
            surfaceBounds.center.x,
            surfaceBounds.center.y - surfaceBounds.size.y / 2 + targetHeight,
            surfaceBounds.center.z
        );

        navMeshSurfaceWalkable.collectObjects = CollectObjects.All;

        navMeshModifierVolume.area = 1; // Not Walkable
        navMeshModifierVolume.size = new Vector3(
            surfaceBounds.size.x,
            surfaceBounds.size.y,
            surfaceBounds.size.z
        );
        navMeshModifierVolume.center = new Vector3(
            surfaceBounds.center.x,
            surfaceBounds.center.y + targetHeight - heightTolerance / 2,
            surfaceBounds.center.z
        );

        navMeshSurfaceObject.minRegionArea = 0.5f;

        navMeshSurfaceWalkable.BuildNavMesh();
        navMeshSurfaceObject.BuildNavMesh();

        // Add mesh collider for each child mesh
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        foreach (MeshFilter mf in meshFilters)
        {
            MeshCollider mc = mf.gameObject.GetComponent<MeshCollider>();
            if (mc == null)
            {
                mc = mf.gameObject.AddComponent<MeshCollider>();
            }
            mc.sharedMesh = mf.sharedMesh;
        }
    }

    /// <summary>
    /// Pulisce i dati della superficie calcolata
    /// </summary>
    public override void ClearSurface()
    {
        // remove all the previous navmesh surfaces
        if (navMeshSurfaceWalkable != null)
            DestroyImmediate(navMeshSurfaceWalkable);
        if (navMeshSurfaceObject != null)
            DestroyImmediate(navMeshSurfaceObject);

        // Destroy all the navmeshsurface in this gameobject
        foreach (var navMeshSurface in GetComponents<NavMeshSurface>())
        {
            DestroyImmediate(navMeshSurface);
        }

        // remove all the mesh colliders added
        MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>();
        foreach (MeshCollider mc in meshColliders)
        {
            DestroyImmediate(mc);
        }

        //surfaceVertices.Clear();
        surfaceBounds = new Bounds();
        Debug.Log("Superficie pulita.");
    }

    private Bounds CalculateBounds()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        MeshFilter[] mfChildren = GetComponentsInChildren<MeshFilter>();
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

    public override Vector3 GetRandomPositionOnWalkableSurface(out bool success)
    {
        return NavMeshUtility.GetRandomNavMeshLocation(navMeshSurfaceWalkable, out success);
    }

    public override Vector3 GetRandomPositionOnObjectSurface(out bool success)
    {
        return NavMeshUtility.GetRandomNavMeshLocation(navMeshSurfaceObject, out success);
    }
}

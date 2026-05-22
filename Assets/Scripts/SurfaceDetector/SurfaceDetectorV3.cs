using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Perception.Randomization.Samplers;

public class SurfaceDetectorV3 : SurfaceDetectorBase
{
    public float binSize = 0.4f; // Ampiezza intervallo
    public int minNumberOfVertices = 20;

    [Tooltip("Target height in metri per il piano orizzontale")]
    public float targetHeight = 0.8f;

    public NavMeshSurface[] navMeshSurfaceObjects;
    public List<NavMeshModifierVolume> navMeshModifierVolumes;

    public NavMeshTriangulation navMeshTriangulationWalkable;
    public List<NavMeshTriangulation> navMeshTriangulationObjects;

    public NavMeshTriangulation navMeshTriangulationObjectsCombined;

    public override void Init()
    {
        // clear existing surfaces
        ClearSurface();

        // init failed flag
        initFailed = false;

        // initialize navMeshModifierVolumes list
        navMeshModifierVolumes = new List<NavMeshModifierVolume>();

        // calculate bounds
        surfaceBounds = TransformUtils.CalculateBounds(gameObject);

        // add new navmesh surfaces
        if (navMeshSurfaceWalkable == null)
            navMeshSurfaceWalkable = this.AddComponent<NavMeshSurface>();

        navMeshSurfaceWalkable.agentTypeID = 0; // Walkable
        navMeshSurfaceWalkable.defaultArea = 0; // Walkable
        navMeshSurfaceWalkable.collectObjects = CollectObjects.All;

        // build walkable navmesh
        navMeshSurfaceWalkable.BuildNavMesh();

        NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();

        if (triangulation.vertices == null || triangulation.vertices.Length == 0)
        {
            initFailed = true;
            return;
        }

        Dictionary<int, int> heightBinsCount = new Dictionary<int, int>();
        Dictionary<int, float> heightBinsSum = new Dictionary<int, float>();

        foreach (var vertex in triangulation.vertices)
        {
            int binIndex = Mathf.FloorToInt(vertex.y / binSize);

            if (heightBinsCount.ContainsKey(binIndex))
            {
                heightBinsCount[binIndex]++;
                heightBinsSum[binIndex] += vertex.y;
            }
            else
            {
                heightBinsCount[binIndex] = 1;
                heightBinsSum[binIndex] = vertex.y;
            }
        }

        // Rimuovi bin con pochi vertici
        List<int> keysToRemove = new List<int>();
        foreach (var bin in heightBinsCount)
        {
            if (bin.Value < minNumberOfVertices)
            {
                // aggiungi alla lista delle chiavi da rimuovere
                keysToRemove.Add(bin.Key);

                // aggiungi un NavMeshModifierVolume per escludere questa altezza
                navMeshModifierVolumes.Add(
                    CreateNavMeshModifierVolume(
                        new Vector3(
                            surfaceBounds.center.x,
                            bin.Key * binSize + binSize / 2,
                            surfaceBounds.center.z
                        ),
                        new Vector3(surfaceBounds.size.x, binSize * 1.1f, surfaceBounds.size.z),
                        1
                    )
                );
            }
        }

        // Rimuovi i bin con pochi vertici dai dizionari
        foreach (var key in keysToRemove)
        {
            heightBinsCount.Remove(key);
            heightBinsSum.Remove(key);
        }

        // Calcola le medie per ogni bin rimasto
        Dictionary<int, float> heightBinsAverage = new Dictionary<int, float>();
        foreach (var bin in heightBinsCount)
        {
            heightBinsAverage[bin.Key] = heightBinsSum[bin.Key] / bin.Value;
        }

        // add NavMeshSurface for each significant height bin
        navMeshSurfaceObjects = new NavMeshSurface[heightBinsCount.Count];

        int index = 0;
        foreach (var bin in heightBinsAverage)
        {
            NavMeshSurface navMeshSurfaceObject = this.AddComponent<NavMeshSurface>();
            navMeshSurfaceObject.agentTypeID =
                NavMeshUtility.GetNavMeshAgentID("Object Agent") ?? 0; // Object
            navMeshSurfaceObject.defaultArea = 3; // Object

            navMeshSurfaceObject.collectObjects = CollectObjects.Volume;
            navMeshSurfaceObject.size = new Vector3(
                surfaceBounds.size.x,
                binSize,
                surfaceBounds.size.z
            );

            navMeshSurfaceObject.center = new Vector3(
                surfaceBounds.center.x,
                bin.Value + targetHeight,
                surfaceBounds.center.z
            );

            navMeshSurfaceObject.minRegionArea = 0.5f;

            navMeshSurfaceObject.BuildNavMesh();

            navMeshSurfaceObjects[index] = navMeshSurfaceObject;

            navMeshModifierVolumes.Add(
                CreateNavMeshModifierVolume(
                    new Vector3(
                        surfaceBounds.center.x,
                        bin.Value + targetHeight,
                        surfaceBounds.center.z
                    ),
                    new Vector3(surfaceBounds.size.x, binSize, surfaceBounds.size.z),
                    1
                )
            );

            index++;
        }

        navMeshSurfaceWalkable.BuildNavMesh();

        CalculateTriangulations();

        // if there are no triangulations for object surfaces, mark init as failed
        if (navMeshTriangulationObjects.Count == 0)
        {
            initFailed = true;
            return;
        }
    }

    private void CalculateTriangulations()
    {
        // start by disabling all the navmesh of the object surfaces
        foreach (var navMeshSurfaceObject in navMeshSurfaceObjects)
        {
            navMeshSurfaceObject.enabled = false;
        }

        // then get the triangulation for the walkable surface
        navMeshTriangulationWalkable = NavMesh.CalculateTriangulation();

        // then get the triangulations for each object surface
        navMeshTriangulationObjects = new List<NavMeshTriangulation>();
        navMeshSurfaceWalkable.enabled = false;
        foreach (var navMeshSurfaceObject in navMeshSurfaceObjects)
        {
            navMeshSurfaceObject.enabled = true;
            NavMeshTriangulation objTriangulation = NavMesh.CalculateTriangulation();
            navMeshSurfaceObject.enabled = false;

            if (objTriangulation.vertices == null || objTriangulation.vertices.Length == 0)
            {
                continue;
            }

            navMeshTriangulationObjects.Add(objTriangulation);
        }

        // all combined triangulation for object surfaces
        foreach (var navMeshSurfaceObject in navMeshSurfaceObjects)
        {
            navMeshSurfaceObject.enabled = true;
        }
        navMeshTriangulationObjectsCombined = NavMesh.CalculateTriangulation();

        // re-enable walkable navmesh
        navMeshSurfaceWalkable.enabled = true;
    }

    public override void ClearSurface()
    {
        // Destroy existing navMeshSurfaceWalkable
        if (navMeshSurfaceWalkable != null)
        {
            DestroyImmediate(navMeshSurfaceWalkable);
        }

        // Destroy existing navMeshSurfaceObjects
        if (navMeshSurfaceObjects != null)
        {
            for (int i = 0; i < navMeshSurfaceObjects.Length; i++)
            {
                if (navMeshSurfaceObjects[i] != null)
                {
                    DestroyImmediate(navMeshSurfaceObjects[i]);
                }
            }
            navMeshSurfaceObjects = null;
        }

        if (navMeshModifierVolumes != null)
        {
            for (int i = 0; i < navMeshModifierVolumes.Count; i++)
            {
                if (navMeshModifierVolumes[i] != null)
                {
                    DestroyImmediate(navMeshModifierVolumes[i]);
                }
            }
            navMeshModifierVolumes = null;
        }

        navMeshTriangulationWalkable = new NavMeshTriangulation();
        navMeshTriangulationObjects = new List<NavMeshTriangulation>();
    }

    public override Vector3 GetRandomPositionOnWalkableSurface(out bool success)
    {
        return NavMeshUtility.GetRandomNavMeshLocation(navMeshSurfaceWalkable, out success);
    }

    public override Vector3 GetClosestPointOnWalkableSurface(
        Vector3 targetPosition,
        float maxDistance,
        out bool success
    )
    {
        CalculateTriangulations();

        return NavMeshUtility.GetClosestPointWithTriangulation(
            navMeshTriangulationWalkable,
            targetPosition,
            maxDistance,
            out success
        );
    }

    public override Vector3 GetRandomPositionOnObjectSurface(out bool success)
    {
        if (navMeshTriangulationObjects == null)
        {
            CalculateTriangulations();
        }

        // Call GetRandomPointFromNavMeshTriangulation from one random triangulation in navMeshTriangulationObjects
        UniformSampler uniformSampler = new UniformSampler(0, navMeshTriangulationObjects.Count);
        int randomIndex = (int)uniformSampler.Sample();
        return NavMeshUtility.GetRandomPointFromNavMeshTriangulation(
            navMeshTriangulationObjects[randomIndex],
            out success
        );
    }

    public override Vector3 GetClosestPointOnObjectSurface(
        Vector3 targetPosition,
        float maxDistance,
        out bool success
    )
    {
        if (navMeshTriangulationObjects == null)
        {
            CalculateTriangulations();
        }

        return NavMeshUtility.GetClosestPointWithTriangulation(
            navMeshTriangulationObjectsCombined,
            targetPosition,
            maxDistance,
            out success
        );
    }

    private NavMeshModifierVolume CreateNavMeshModifierVolume(
        Vector3 center,
        Vector3 size,
        int area
    )
    {
        NavMeshModifierVolume navMeshModifierVolume = this.AddComponent<NavMeshModifierVolume>();
        navMeshModifierVolume.area = area;
        navMeshModifierVolume.size = size;
        navMeshModifierVolume.center = center;
        return navMeshModifierVolume;
    }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Perception.Randomization.Parameters;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;

public abstract class ObjectSurfacePlacerBase : Randomizer, IRandomizer
{
    [Serializable]
    public struct ObjectSurfacePlacerSettings
    {
        [Header("Objects to Place")]
        [Tooltip("List of objects to place on the surface.")]
        public List<string> objectsToPlace;

        [Tooltip("Maximum number of objects to place on the surface.")]
        public int maxObjectsToPlace;

        [Header("Collision Avoidance")]
        [Tooltip("Moltiplicatore per la distanza minima tra oggetti")]
        public float minDistanceMultiplier;

        [Header("Placement Attempts")]
        [Tooltip("Maximum number of attempts to place each object.")]
        public int maxAttempts;

        [Header("Rotation Settings")]
        [Tooltip("If true, objects will be randomly rotated when placed.")]
        public bool randomRotateObjects;

        [Tooltip("If true, objects will be rotated around the X axis.")]
        public bool rotateOnX;

        [Tooltip("If true, objects will be rotated around the Y axis.")]
        public bool rotateOnY;

        [Tooltip("If true, objects will be rotated around the Z axis.")]
        public bool rotateOnZ;

        [Tooltip("Maximum distance from walkable surface to consider a position valid.")]
        public float maxDistanceFromWalkable;

        [Tooltip(
            "No duplicates will be placed if the same object is already present in the scene."
        )]
        public bool noDuplicates;
    }

    [Tooltip("Settings for the surface and objects to place on it.")]
    public ObjectSurfacePlacerSettings settings = new ObjectSurfacePlacerSettings
    {
        maxObjectsToPlace = 10,
        maxAttempts = 50,
        minDistanceMultiplier = 1.2f,
        randomRotateObjects = true,
        rotateOnX = false,
        rotateOnY = true,
        rotateOnZ = false,
        maxDistanceFromWalkable = 1.0f,
        noDuplicates = true,
    };

    protected HOIScenario hoiScenario;
    protected GameObject objectsContainer;

    [HideInInspector]
    public List<GameObject> currentActiveObjects = new List<GameObject>();

    private List<GameObject> currentInstantiatedObjects = new List<GameObject>();

    protected UniformSampler uniformSampler = new UniformSampler(0f, 1f);
    protected IntegerParameter integerParameter = new IntegerParameter();

    public List<PlacedObject> placedObjectsThisIteration = new List<PlacedObject>();

    public bool ready { get; set; }

    protected override void OnAwake()
    {
        base.OnAwake();
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        objectsContainer = new GameObject("Objects");

        if (settings.objectsToPlace.Count == 0)
        {
            Debug.LogError("No objects specified for ObjectSurfacePlacer.");
        }
    }

    protected override void OnIterationStart()
    {
        ready = false;
    }

    protected override void OnIterationEnd()
    {
        // Reset the state for the next iteration
        ready = false;

        // Clear the current active objects list
        currentActiveObjects.Clear();
        // Clear placed objects tracking
        placedObjectsThisIteration.Clear();

        // Destroy all instantiated objects
        foreach (var obj in currentInstantiatedObjects)
        {
            GameObject.Destroy(obj);
        }
        currentInstantiatedObjects.Clear();
    }

    protected override void OnUpdate()
    {
        if (
            ready
            || hoiScenario.surfaceDetector == null
            || hoiScenario.surfaceDetector.IsBaked() == false
        )
            return;

        List<string> validObjectsToPlace = new List<string>(settings.objectsToPlace);

        integerParameter.value = new UniformSampler(
            0,
            validObjectsToPlace.Count - 1,
            minAllowed: 0,
            maxAllowed: validObjectsToPlace.Count - 1
        );
        // Place new objects
        for (
            int i = 0;
            i < settings.maxAttempts
                && currentActiveObjects.Count < settings.maxObjectsToPlace
                && validObjectsToPlace.Count > 0;
            i++
        )
        {
            GameObject instantiatedObject = null;

            // Randomly select an object from the pool
            int integerSample = integerParameter.Sample();

            string obj_path = validObjectsToPlace[integerSample];

            GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(obj_path);

            try
            {
                instantiatedObject = (GameObject)
                    PrefabUtility.InstantiatePrefab(obj, objectsContainer.transform);
            }
            catch
            {
                GameObject.Destroy(instantiatedObject);
                continue;
            }
            currentInstantiatedObjects.Add(instantiatedObject);

            // Randomize rotation if enabled
            if (settings.randomRotateObjects)
            {
                Vector3 randomRotation = Vector3.zero;
                if (settings.rotateOnX)
                    randomRotation.x = uniformSampler.Sample() * 360f;
                if (settings.rotateOnY)
                    randomRotation.y = uniformSampler.Sample() * 360f;
                if (settings.rotateOnZ)
                    randomRotation.z = uniformSampler.Sample() * 360f;
                instantiatedObject.transform.rotation = Quaternion.Euler(randomRotation);
            }

            // Get the ObjectBoundsInfo component
            ObjectBoundsInfo boundsInfo = instantiatedObject.GetComponent<ObjectBoundsInfo>();

            // Get a random position for the object on the selected surface
            Vector3 candidatePosition = GetRandomPositionForObject(
                instantiatedObject,
                out bool success
            );

            if (success)
            {
                boundsInfo.SetPositionAtBase(candidatePosition);
                currentActiveObjects.Add(instantiatedObject);

                // Remove the object from the valid objects list if no duplicates are allowed
                if (settings.noDuplicates)
                {
                    validObjectsToPlace.Remove(obj_path);

                    integerParameter.value = new UniformSampler(
                        0,
                        validObjectsToPlace.Count - 1,
                        minAllowed: 0,
                        maxAllowed: validObjectsToPlace.Count - 1
                    );
                }
            }
            else
            {
                GameObject.Destroy(instantiatedObject);
            }
        }
        hoiScenario.currentActiveObjects = currentActiveObjects;
        ready = true;
    }

    public abstract Vector3 GetRandomPositionForObject(
        GameObject targetObject,
        out bool success,
        bool requireNavMeshPath = false
    );

    public PlacedObject GetPlacedObjectById(int objectId)
    {
        return placedObjectsThisIteration.Find(obj => obj.objectId == objectId);
    }
}

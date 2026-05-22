using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;
using UnityEngine.ResourceManagement.AsyncOperations;

[Serializable]
[AddRandomizerMenu("Perception/Environment Randomizer")]
public class EnvironmentRandomizer : Randomizer, IRandomizer
{
    [Serializable]
    public struct EnvironmentRandomizerSettings
    {
        [Tooltip("Container GameObject for instantiated environment prefabs.")]
        public GameObject environmentContainer;

        public List<string> prefabPaths;
        public int numberOfIteractionsSameEnv;
    }

    public EnvironmentRandomizerSettings settings = new EnvironmentRandomizerSettings
    {
        environmentContainer = null,
        prefabPaths = new List<string>(),
        numberOfIteractionsSameEnv = 1,
    };

    UniformSampler uniformSampler;

    int tmp_current_iteraction;
    public bool ready { get; set; }
    HOIScenario hoiScenario;

    GameObject currentEnvironment;

    private AsyncOperationHandle<GameObject> currentHandle;

    protected override void OnAwake()
    {
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;

        if (settings.prefabPaths == null || settings.prefabPaths.Count == 0)
        {
            Debug.LogError("EnvironmentRandomizer: prefabPaths vuoto!");
            return;
        }

        tmp_current_iteraction = 0;

        uniformSampler = new UniformSampler
        {
            range = new FloatRange(0, settings.prefabPaths.Count),
        };
    }

    protected override void OnIterationStart()
    {
        ready = false;

        if (tmp_current_iteraction % settings.numberOfIteractionsSameEnv == 0)
        {
            ReleasePreviousEnv();

            int idx = (int)uniformSampler.Sample();
            var prefabPathToLoad = settings.prefabPaths[idx];

            Debug.Log($"[Iter {tmp_current_iteraction}] Caricamento: {prefabPathToLoad}");

            var op = Addressables.InstantiateAsync(
                prefabPathToLoad,
                Vector3.zero,
                Quaternion.identity,
                settings.environmentContainer.transform
            );

            op.WaitForCompletion();
            currentHandle = op;
            currentEnvironment = currentHandle.Result;

            if (op.Status == AsyncOperationStatus.Succeeded && currentHandle.IsValid())
            {
                hoiScenario.surfaceDetector =
                    currentHandle.Result.GetComponent<SurfaceDetectorBase>();
                GenerateCollidersSafe(currentHandle.Result);
                Debug.Log($"[Iter {tmp_current_iteraction}] Ambiente caricato OK");
            }
            else
            {
                Debug.LogError(
                    $"[Iter {tmp_current_iteraction}] ERRORE caricamento {prefabPathToLoad}"
                );
            }
        }

        ready = true;
    }

    private void GenerateCollidersSafe(GameObject environment)
    {
        var meshFilters = environment.GetComponentsInChildren<MeshFilter>();
        foreach (var mf in meshFilters)
        {
            if (mf.GetComponent<MeshCollider>() == null)
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        }
    }

    protected override void OnIterationEnd()
    {
        if (
            tmp_current_iteraction % settings.numberOfIteractionsSameEnv
            == settings.numberOfIteractionsSameEnv - 1
        )
        {
            Debug.Log($"[Iter {tmp_current_iteraction}] Rilascio ambiente dopo ultimo uso");
            hoiScenario.surfaceDetector = null;
        }
        tmp_current_iteraction++;

        ready = false;
    }

    private void ReleasePreviousEnv()
    {
        if (currentEnvironment != null)
        {
            Debug.Log("Rilascio ambiente precedente");
            Addressables.ReleaseInstance(currentHandle);
            hoiScenario.surfaceDetector = null;
        }
    }
}

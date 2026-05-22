using System.Collections;
using System.Collections.Generic;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;

public class GraspXLCleanup : MonoBehaviour
{
    public List<string> prefabPaths;
    public int currentStep = 0;
    private int totalSteps = 0;
    private EditorCoroutine delayCoroutine;

    private GameObject instance;

    private string currentPrefabPath;

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string condition, string stacktrace, LogType type)
    {
        // Delete the instantiated prefab if an error occurs
        AssetDatabase.DeleteAsset(currentPrefabPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Prefab eliminato: {currentPrefabPath}");
    }

    public void StartCleanup()
    {
        currentStep = 0;
        totalSteps = prefabPaths.Count;
        // Implementation for GraspXL cleanup
        if (prefabPaths == null || prefabPaths.Count == 0)
        {
            Debug.LogError("No prefab paths provided for GraspXLCleanup.");
            return;
        }
        UpdateCleanup();
    }

    public void UpdateCleanup()
    {
        // Implementation to update cleanup if needed
        if (currentStep >= totalSteps)
        {
            return;
        }

        try
        {
            // Load the prefab
            currentPrefabPath = prefabPaths[currentStep];
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(currentPrefabPath);

            // Instantiate the prefab for processing
            instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        }
        catch (System.Exception ex)
        {
            StopCleanup();
            Debug.LogError($"Error during GraspXLCleanup at step {currentStep}: {ex.Message}");
            return;
        }

        currentStep++;

        delayCoroutine = EditorCoroutineUtility.StartCoroutineOwnerless(DelayedUpdateCleanup());
    }

    private IEnumerator DelayedUpdateCleanup()
    {
        yield return null; // Wait for one frame

        // Destroy the instantiated prefab after processing
        if (instance != null)
            DestroyImmediate(instance);

        UpdateCleanup();
    }

    public void StopCleanup()
    {
        if (delayCoroutine != null)
        {
            EditorCoroutineUtility.StopCoroutine(delayCoroutine);
            delayCoroutine = null;
        }
    }
}

[CustomEditor(typeof(GraspXLCleanup))]
public class GraspXLCleanupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GraspXLCleanup graspXLCleanup = (GraspXLCleanup)target;
        if (GUILayout.Button("Collect Prefabs"))
        {
            string abs = EditorUtility.OpenFolderPanel(
                "Cartella prefabs",
                Application.dataPath,
                ""
            );

            if (string.IsNullOrEmpty(abs) || !abs.StartsWith(Application.dataPath))
            {
                Debug.LogWarning("Selezione annullata o cartella fuori da Assets.");
                return;
            }

            graspXLCleanup.prefabPaths = UtilsFunctions.GetAllPathsOfExtensionsInDirectory(
                abs,
                new string[] { ".prefab" }
            );
        }

        if (GUILayout.Button("Run Cleanup"))
        {
            graspXLCleanup.StartCleanup();
        }

        if (GUILayout.Button("Stop preprocessing"))
        {
            graspXLCleanup.StopCleanup();
        }
    }
}

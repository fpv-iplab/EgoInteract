using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using NUnit.Framework;
using OpenCover.Framework.Model;
using Unity.EditorCoroutines.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Perception.GroundTruth.LabelManagement;
using VHACD.Unity;

public class GraspXLPreprocessMeshes : MonoBehaviour
{
    private Labeling labelingReference;

    [HideInInspector]
    public string savePath;
    public List<string> meshPaths;
    public int currentStep = 0;
    private int totalSteps = 0;
    private bool isProcessing = false;

    // Some parameter for VHACD
    private ComplexCollider currentComplexCollider;

    private GameObject currentGameObject;

    private EditorCoroutine delayCoroutine;

    public IdLabelConfig myIdLabelConfig;

    public void StartPreprocess()
    {
        currentStep = 0;
        totalSteps = meshPaths.Count;

        if (labelingReference == null)
        {
            labelingReference = GetComponent<Labeling>();
            if (labelingReference == null)
            {
                Debug.LogWarning("Il GameObject di riferimento non ha un componente Labeling.");
                return;
            }
        }

        isProcessing = true;
        UpdatePreprocess();
    }

    public void StopPreprocess()
    {
        if (delayCoroutine != null)
            EditorCoroutineUtility.StopCoroutine(delayCoroutine);
        isProcessing = false;
    }

    private void UpdatePreprocess()
    {
        try
        {
            if (!isProcessing)
            {
                EditorUtility.ClearProgressBar();
                return;
            }

            EditorUtility.DisplayProgressBar(
                "Esecuzione del metodo...",
                $"Passo {currentStep + 1} di {totalSteps}",
                currentStep / (float)totalSteps
            );

            GameObject mesh = AssetDatabase.LoadAssetAtPath<GameObject>(meshPaths[currentStep]);
            currentGameObject = Instantiate(mesh);
            currentGameObject.name = mesh.name;
            ObjectBoundsInfo objectBoundsInfo = currentGameObject.AddComponent<ObjectBoundsInfo>();

            objectBoundsInfo.SetPivot(objectBoundsInfo.GetLowestPosition());

            objectBoundsInfo.transform.position = Vector3.zero;

            currentGameObject.AddComponent<Rigidbody>();
            currentComplexCollider = currentGameObject.AddComponent<ComplexCollider>();

            Labeling labeling = currentGameObject.AddComponent<Labeling>();
            labeling.labels = labelingReference.labels;

            if (myIdLabelConfig != null)
            {
                foreach (string labelToAdd in labeling.labels)
                {
                    // Controlla se l'etichetta esiste già nel Config per non creare duplicati
                    bool exists = myIdLabelConfig.labelEntries.Any(entry =>
                        entry.label == labelToAdd
                    );

                    if (!exists)
                    {
                        // Crea una nuova voce
                        var newEntry = new IdLabelEntry
                        {
                            label = labelToAdd,
                            id = myIdLabelConfig.labelEntries.Count + 1, // ID incrementale
                        };

                        // Aggiunge la voce alla lista del Config
                        ((List<IdLabelEntry>)myIdLabelConfig.labelEntries).Add(newEntry);

                        // IMPORTANTE: Segnala a Unity che l'asset è cambiato o non lo salverà su disco
#if UNITY_EDITOR
                        UnityEditor.EditorUtility.SetDirty(myIdLabelConfig);
#endif
                        Debug.Log($"Aggiunta nuova label al Config: {labelToAdd}");
                    }
                }
            }

            //EditorApplication.delayCall += DelayedCalculateColliders;

            delayCoroutine = EditorCoroutineUtility.StartCoroutineOwnerless(
                DelayedCalculateColliders()
            );

            currentStep++;
            if (currentStep >= totalSteps)
            {
                isProcessing = false;
            }

            EditorUtility.ClearProgressBar();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            isProcessing = false;
            EditorUtility.ClearProgressBar();
        }
    }

    private IEnumerator DelayedCalculateColliders()
    {
        if (currentComplexCollider == null || currentGameObject == null)
            yield break;

        ComplexColliderEditor complexColliderEditor = null;

        if (!Directory.Exists(savePath))
            Directory.CreateDirectory(savePath);

        // create a directory with the same name as the prefab
        if (!Directory.Exists(Path.Combine(savePath, currentGameObject.name)))
            Directory.CreateDirectory(Path.Combine(savePath, currentGameObject.name));

        string prefabPath = Path.Combine(
            savePath,
            currentGameObject.name,
            currentGameObject.name + ".prefab"
        );

        // if the prefab already exists, skip this mesh
        if (!System.IO.File.Exists(prefabPath))
        {
            try
            {
                complexColliderEditor =
                    Editor.CreateEditor(currentComplexCollider, typeof(ComplexColliderEditor))
                    as ComplexColliderEditor;
                complexColliderEditor.Properties();
                complexColliderEditor._quality.intValue = 1;
                complexColliderEditor.serializedObject.ApplyModifiedProperties();
                complexColliderEditor.ApplyDefaultParams(1);
                complexColliderEditor.serializedObject.ApplyModifiedProperties();
                complexColliderEditor.CalculateColliders(
                    currentComplexCollider.Parameters,
                    null,
                    true
                );

                // if there is no collider generated, skip this mesh
                if (currentComplexCollider.GetComponent<Collider>() != null)
                { // Save the prefab in savepath variable
                    PrefabUtility.SaveAsPrefabAsset(currentGameObject, prefabPath); // Save the prefab in savepath variable
                    DestroyImmediate(complexColliderEditor);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (complexColliderEditor != null)
                    DestroyImmediate(complexColliderEditor);
                EditorUtility.ClearProgressBar();
            }
        }

        DestroyImmediate(currentGameObject);
        UpdatePreprocess();
    }
}

[CustomEditor(typeof(GraspXLPreprocessMeshes))]
public class GraspXLPreprocessMeshesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Disegna l'inspector normale
        DrawDefaultInspector();

        GraspXLPreprocessMeshes script = (GraspXLPreprocessMeshes)target;

        if (GUILayout.Button("Seleziona mesh"))
        {
            string abs = EditorUtility.OpenFolderPanel(
                "Cartella modelli",
                Application.dataPath,
                ""
            );
            if (string.IsNullOrEmpty(abs) || !abs.StartsWith(Application.dataPath))
            {
                Debug.LogWarning("Selezione annullata o cartella fuori da Assets.");
                return;
            }

            string folderRel = "Assets" + abs.Substring(Application.dataPath.Length);
            // Cerca tutti gli asset nella cartella e sottocartelle
            string[] guids = AssetDatabase.FindAssets("", new[] { folderRel });
            if (script.meshPaths == null)
                script.meshPaths = new List<string>();
            script.meshPaths.Clear();
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (
                    path.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)
                )
                    script.meshPaths.Add(path);
            }
        }

        if (GUILayout.Button("Preprocessa mesh selezionate"))
        {
            // save path
            script.savePath = EditorUtility.OpenFolderPanel(
                "Seleziona cartella di salvataggio",
                Application.dataPath,
                ""
            );

            script.StartPreprocess();
        }

        if (GUILayout.Button("Ferma preprocessamento"))
        {
            script.StopPreprocess();
        }
    }
}

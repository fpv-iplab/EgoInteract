using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PerceptionUtils))]
public class PerceptionUtilsEditor : Editor
{
    HOIScenario hoiScenario;

    public override void OnInspectorGUI()
    {
        // Disegna l'inspector normale
        DrawDefaultInspector();
        if (hoiScenario == null)
            hoiScenario = FindFirstObjectByType<HOIScenario>();

        if (GUILayout.Button("Seleziona path degli environment prefabs"))
        {
            EnvironmentRandomizer environmentRandomizer = hoiScenario
                .randomizers.OfType<EnvironmentRandomizer>()
                .FirstOrDefault();
            if (environmentRandomizer == null)
            {
                Debug.LogWarning("Nessun EnvironmentRandomizer trovato nello scenario attivo.");
                return;
            }

            environmentRandomizer.settings.prefabPaths.Clear();

            string abs = EditorUtility.OpenFolderPanel(
                "Cartella prefab",
                Path.Combine(Application.dataPath, "Prefabs/HM3D"),
                ""
            );

            environmentRandomizer.settings.prefabPaths =
                UtilsFunctions.GetAllPathsOfExtensionsInDirectory(abs, new string[] { "prefab" });
        }

        if (GUILayout.Button("Selezione path prefabs oggetti"))
        {
            ObjectSurfacePlacerBase objectSurfacePlacer = hoiScenario
                .randomizers.OfType<ObjectSurfacePlacerBase>()
                .FirstOrDefault();
            if (objectSurfacePlacer == null)
            {
                Debug.LogWarning("Nessun ObjectSurfacePlacer trovato nello scenario attivo.");
                return;
            }

            objectSurfacePlacer.settings.objectsToPlace.Clear();

            string abs = EditorUtility.OpenFolderPanel(
                "Cartella prefab oggetti",
                Path.Combine(Application.dataPath, "Prefabs/Objaverse-XL"),
                ""
            );

            objectSurfacePlacer.settings.objectsToPlace =
                UtilsFunctions.GetAllPathsOfExtensionsInDirectory(abs, new string[] { "prefab" });
        }
    }
}

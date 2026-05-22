using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SurfaceDetector))]
public class SurfaceDetectorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Disegna l'inspector normale
        DrawDefaultInspector();

        // Aggiungi uno spazio
        EditorGUILayout.Space();

        // Ottieni il riferimento al target
        SurfaceDetector detector = (SurfaceDetector)target;

        // Crea il bottone
        if (GUILayout.Button("Calcola Superficie", GUILayout.Height(30)))
        {
            detector.Init();

            // Forza Unity a salvare le modifiche e aggiornare la scena
            EditorUtility.SetDirty(detector);
            SceneView.RepaintAll();
        }

        // Bottone per pulire i dati

        EditorGUILayout.Space();
        if (GUILayout.Button("Pulisci Superficie", GUILayout.Height(25)))
        {
            detector.ClearSurface();
            EditorUtility.SetDirty(detector);
            SceneView.RepaintAll();
        }
    }
}

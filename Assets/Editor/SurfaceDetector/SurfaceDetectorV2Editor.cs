using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SurfaceDetectorV2))]
public class SurfaceDetectorV2Editor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        SurfaceDetectorV2 surfaceDetector = (SurfaceDetectorV2)target;

        EditorGUILayout.Space();

        if (GUILayout.Button("Init"))
        {
            surfaceDetector.Init();
        }

        if (GUILayout.Button("Clear Surface"))
        {
            surfaceDetector.ClearSurface();
        }
    }
}

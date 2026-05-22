using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SurfaceDetectorBase), true)]
public class SurfaceDetectorBaseEditor : Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        SurfaceDetectorBase surfaceDetector = (SurfaceDetectorBase)target;

        EditorGUILayout.Space();

        if (GUILayout.Button("Init"))
        {
            surfaceDetector.Init();
        }

        if (GUILayout.Button("Clear Surface"))
        {
            surfaceDetector.ClearSurface();
        }

        if (GUILayout.Button("Spawn Object in Random position on Walkable Surface"))
        {
            bool success;
            Vector3 position = surfaceDetector.GetRandomPositionOnWalkableSurface(out success);
            if (success)
            {
                surfaceDetector.objectToPlace.transform.position = position;
            }
            else
            {
                Debug.LogWarning("Failed to get random position on walkable surface.");
            }
        }

        if (GUILayout.Button("Spawn Object in Random position on Object Surface"))
        {
            bool success;
            Vector3 position = surfaceDetector.GetRandomPositionOnObjectSurface(out success);
            if (success)
            {
                surfaceDetector.objectToPlace.transform.position = position;
            }
            else
            {
                Debug.LogWarning("Failed to get random position on object surface.");
            }
        }
    }
}

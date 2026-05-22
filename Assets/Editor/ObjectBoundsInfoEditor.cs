using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ObjectBoundsInfo))]
public class ObjectBoundsInfoEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw the default inspector
        DrawDefaultInspector();

        // Add a space for better layout
        EditorGUILayout.Space();

        // Get the target component
        ObjectBoundsInfo boundsInfo = (ObjectBoundsInfo)target;

        // Create a button to recalculate bounds
        if (GUILayout.Button("Recalculate Bounds", GUILayout.Height(30)))
        {
            boundsInfo.CalculateBounds();
            EditorUtility.SetDirty(boundsInfo);
            SceneView.RepaintAll();
        }
    }
}

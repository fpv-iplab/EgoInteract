using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GraspControllerBase), true)]
public class GraspControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GraspControllerBase controller = (GraspControllerBase)target;

        EditorGUILayout.Space();

        if (GUILayout.Button("Init Hand Position"))
        {
            controller.InitHandPosition();
            EditorUtility.SetDirty(controller);
        }

        if (GUILayout.Button("Grasp"))
        {
            controller.Grasp();
            EditorUtility.SetDirty(controller);
        }

        EditorGUILayout.Space();
    }
}

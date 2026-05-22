using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BoneRotationControl))]
public class BoneRotationControlEditor : Editor
{
    void OnEnable()
    {
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndoRedo;
    }

    void OnUndoRedo()
    {
        BoneRotationControl control = (BoneRotationControl)target;
        control.Rotate();
        EditorUtility.SetDirty(control);
        Repaint(); // Aggiorna la UI dell’editor
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BoneRotationControl control = (BoneRotationControl)target;

        Undo.RecordObject(control, "bone_rotation_change");

        control.rotationSlider.x = EditorGUILayout.Slider(
            "Rotation X",
            control.rotationSlider.x,
            -180f,
            180f
        );
        control.rotationSlider.y = EditorGUILayout.Slider(
            "Rotation Y",
            control.rotationSlider.y,
            -180f,
            180f
        );
        control.rotationSlider.z = EditorGUILayout.Slider(
            "Rotation Z",
            control.rotationSlider.z,
            -180f,
            180f
        );

        EditorGUILayout.Space();

        if (GUI.changed)
        {
            control.Rotate();
            EditorUtility.SetDirty(control);
        }

        if (GUILayout.Button("Reset Rotation"))
        {
            Undo.RecordObject(control, "Reset Rotation");
            control.rotationSlider = Vector3.zero;
            control.ResetRotation();
            EditorUtility.SetDirty(control);
        }
    }
}

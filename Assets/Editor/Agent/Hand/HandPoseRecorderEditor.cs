using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HandPoseRecorder))]
public class HandPoseRecorderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        HandPoseRecorder recorder = (HandPoseRecorder)target;

        EditorGUILayout.Space();

        if (GUILayout.Button("Try to Generate Closed Pose"))
        {
            recorder.GenerateClosedPose();
            EditorUtility.SetDirty(recorder);
        }

        EditorGUILayout.Space();

        // Pulsanti Salva
        if (GUILayout.Button("Save Open Pose"))
        {
            recorder.hand.closeHandBlend = 0f;
            recorder.RecordOpenPose();
            EditorUtility.SetDirty(recorder);
        }

        if (GUILayout.Button("Save Closed Pose"))
        {
            recorder.hand.closeHandBlend = 1f;
            recorder.RecordClosedPose();
            EditorUtility.SetDirty(recorder);
        }

        EditorGUILayout.Space();

        // Pulsanti Applica
        if (GUILayout.Button("Apply Open Pose"))
        {
            recorder.hand.closeHandBlend = 0f;
            recorder.ApplyOpenPose();
            EditorUtility.SetDirty(recorder);
        }

        if (GUILayout.Button("Apply Closed Pose"))
        {
            recorder.hand.closeHandBlend = 1f;
            recorder.ApplyClosedPose();
            EditorUtility.SetDirty(recorder);
        }
    }
}

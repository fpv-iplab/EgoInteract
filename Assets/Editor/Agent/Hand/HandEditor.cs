using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Hand))]
public class HandEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        serializedObject.Update();

        Hand hand = (Hand)target;

        // If the hand is not initialized, show an allert
        if (!hand.initialized)
        {
            EditorGUILayout.HelpBox(
                "Hand not initialized. Please click the Init button.",
                MessageType.Warning
            );
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Init"))
        {
            hand.Init();
            EditorUtility.SetDirty(target);
        }

        if (!hand.initialized)
            return;

        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();

        SerializedProperty closeHandBlendProp = serializedObject.FindProperty("closeHandBlend");
        EditorGUILayout.Slider(closeHandBlendProp, 0f, 1f, new GUIContent("Close hand"));

        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
            hand.BlendPoses();
            EditorUtility.SetDirty(target);
        }

        // TODO: Controllare il numero di bones per dito dinamicamente
        for (int boneIndex = 0; boneIndex < 3; boneIndex++)
        {
            EditorGUILayout.LabelField($"Close bone {boneIndex + 1} only", EditorStyles.boldLabel);
            foreach (Finger finger in hand.Fingers)
            {
                EditorGUI.BeginChangeCheck();

                finger.SetBlendWeight(
                    EditorGUILayout.Slider(
                        finger.fingerType.ToString(),
                        finger.GetBlendWeight(boneIndex),
                        0f,
                        1f
                    ),
                    boneIndex
                );

                if (EditorGUI.EndChangeCheck())
                {
                    serializedObject.ApplyModifiedProperties();

                    hand.BlendPoses(finger.fingerType, boneIndex);
                    EditorUtility.SetDirty(target);
                }
            }

            EditorGUILayout.Space();
        }

        if (GUILayout.Button("Reset fingers"))
        {
            hand.OpenHand();
            EditorUtility.SetDirty(target);
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Create an hand mesh copy"))
        {
            GameObject parentMeshCopy = Instantiate(hand.agentManager.gameObject);
            UtilsFunctions.RemoveAllComponentsExcept<Transform>(parentMeshCopy);
            GameObject utils = UtilsFunctions
                .FindDeepChild(parentMeshCopy.transform, "Utils")
                .gameObject;
            DestroyImmediate(utils);

            Transform wrist = UtilsFunctions.FindDeepChild(
                parentMeshCopy.transform,
                hand.isLeftHand ? "left_wrist" : "right_wrist"
            );

            wrist.parent = null;

            parentMeshCopy.transform.parent = wrist;
            parentMeshCopy.transform.localScale = Vector3.zero;
            parentMeshCopy.transform.localPosition = Vector3.zero;
            parentMeshCopy.transform.localRotation = Quaternion.identity;
            wrist.name = $"HandMeshCopy{(hand.isLeftHand ? "Left" : "Right")}";
            CopyObjectTransform copyObjectTransform = wrist.AddComponent<CopyObjectTransform>();
            copyObjectTransform.reference = hand.transform.gameObject;
            copyObjectTransform.Init();
        }
    }
}

using System;
using MxM;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AgentManager))]
public class AgentManagerEditor : Editor
{
    Type[] GraspTrajectoryGeneratorTypes;
    string[] graspTrajectoryGeneratorTypeNames;
    int selectedIndexGraspTrajectoryGenerator = 0;

    Type[] GraspTrajectoryExecutorTypes;
    string[] graspTrajectoryExecutorTypeNames;
    int selectedIndexGraspTrajectoryExecutor = 0;

    public void OnEnable()
    {
        GraspTrajectoryGeneratorTypes =
            UtilsFunctions.GetAllDerivedTypes<GraspTrajectoryGeneratorBase>();
        graspTrajectoryGeneratorTypeNames = Array.ConvertAll(
            GraspTrajectoryGeneratorTypes,
            type => type.Name
        );
        GraspTrajectoryExecutorTypes =
            UtilsFunctions.GetAllDerivedTypes<GraspTrajectoryExecutorBase>();
        graspTrajectoryExecutorTypeNames = Array.ConvertAll(
            GraspTrajectoryExecutorTypes,
            type => type.Name
        );
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        AgentManager agentManager = (AgentManager)target;

        EditorGUILayout.Space();

        selectedIndexGraspTrajectoryGenerator = EditorGUILayout.Popup(
            "Select Trajectory Generator",
            selectedIndexGraspTrajectoryGenerator,
            graspTrajectoryGeneratorTypeNames
        );

        if (GUILayout.Button("Assign Selected Trajectory"))
        {
            var old = agentManager.GetComponent<GraspTrajectoryGeneratorBase>() as Component;
            if (old != null)
                DestroyImmediate(old);

            agentManager.gameObject.AddComponent(
                GraspTrajectoryGeneratorTypes[selectedIndexGraspTrajectoryGenerator]
            );
            agentManager.graspTrajectoryGenerator =
                agentManager.GetComponent<GraspTrajectoryGeneratorBase>();
            agentManager.graspTrajectoryGenerator.debugMode = agentManager.debugMode;
            EditorUtility.SetDirty(agentManager);
        }

        EditorGUILayout.Space();
        selectedIndexGraspTrajectoryExecutor = EditorGUILayout.Popup(
            "Select Trajectory Executor",
            selectedIndexGraspTrajectoryExecutor,
            graspTrajectoryExecutorTypeNames
        );
        if (GUILayout.Button("Assign Selected Executor"))
        {
            var old = agentManager.GetComponent<GraspTrajectoryExecutorBase>() as Component;
            if (old != null)
                DestroyImmediate(old);

            agentManager.gameObject.AddComponent(
                GraspTrajectoryExecutorTypes[selectedIndexGraspTrajectoryExecutor]
            );
            agentManager.graspTrajectoryExecutor =
                agentManager.GetComponent<GraspTrajectoryExecutorBase>();
            EditorUtility.SetDirty(agentManager);
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Init"))
        {
            agentManager.Init();
            EditorUtility.SetDirty(agentManager);
        }
    }
}

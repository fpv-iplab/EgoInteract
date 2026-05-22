using System.Collections.Generic;
using RootMotion.FinalIK;
using UnityEditor;
using UnityEngine;

public class RootMotionVisualizer : MonoBehaviour
{
    private FullBodyBipedIK fullBodyBipedIK;
    public List<Transform> leftHandBones = new List<Transform>();
    public List<Transform> rightHandBones = new List<Transform>();

    public bool debugMode = false;

    private void OnValidate()
    {
        fullBodyBipedIK = GetComponent<FullBodyBipedIK>();
    }

    private void FindFingerBones()
    {
        foreach (string boneName in HandBones.HandLeftBoneNames)
        {
            Transform boneTransform = UtilsFunctions.FindDeepChild(transform, boneName);
            if (boneTransform != null)
            {
                leftHandBones.Add(boneTransform);
            }
        }

        foreach (string boneName in HandBones.HandRightBoneNames)
        {
            Transform boneTransform = UtilsFunctions.FindDeepChild(transform, boneName);
            if (boneTransform != null)
            {
                rightHandBones.Add(boneTransform);
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (!debugMode)
            return;

        if (fullBodyBipedIK == null)
            return;

        if (rightHandBones.Count == 0 || leftHandBones.Count == 0)
        {
            FindFingerBones();
        }

        DrawSphereOverlay(fullBodyBipedIK.references.leftHand.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightHand.position);
        DrawSphereOverlay(fullBodyBipedIK.references.leftForearm.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightForearm.position);
        DrawSphereOverlay(fullBodyBipedIK.references.leftUpperArm.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightUpperArm.position);

        DrawSphereOverlay(fullBodyBipedIK.references.leftFoot.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightFoot.position);
        DrawSphereOverlay(fullBodyBipedIK.references.leftCalf.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightCalf.position);
        DrawSphereOverlay(fullBodyBipedIK.references.leftThigh.position);
        DrawSphereOverlay(fullBodyBipedIK.references.rightThigh.position);

        DrawSphereOverlay(fullBodyBipedIK.references.pelvis.position);

        DrawSphereOverlay(fullBodyBipedIK.references.head.position);

        DrawLineOverlay(
            fullBodyBipedIK.references.leftUpperArm.position,
            fullBodyBipedIK.references.leftForearm.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.leftForearm.position,
            fullBodyBipedIK.references.leftHand.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.rightUpperArm.position,
            fullBodyBipedIK.references.rightForearm.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.rightForearm.position,
            fullBodyBipedIK.references.rightHand.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.leftThigh.position,
            fullBodyBipedIK.references.leftCalf.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.leftCalf.position,
            fullBodyBipedIK.references.leftFoot.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.rightThigh.position,
            fullBodyBipedIK.references.rightCalf.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.rightCalf.position,
            fullBodyBipedIK.references.rightFoot.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.pelvis.position,
            fullBodyBipedIK.references.leftThigh.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.pelvis.position,
            fullBodyBipedIK.references.rightThigh.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.pelvis.position,
            fullBodyBipedIK.references.rightUpperArm.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.pelvis.position,
            fullBodyBipedIK.references.leftUpperArm.position
        );
        DrawLineOverlay(
            fullBodyBipedIK.references.rightUpperArm.position,
            fullBodyBipedIK.references.leftUpperArm.position
        );

        // finger bones
        DrawLineOverlay(leftHandBones[0].position, leftHandBones[1].position);
        DrawLineOverlay(leftHandBones[1].position, leftHandBones[2].position);

        DrawLineOverlay(leftHandBones[3].position, leftHandBones[4].position);
        DrawLineOverlay(leftHandBones[4].position, leftHandBones[5].position);

        DrawLineOverlay(leftHandBones[6].position, leftHandBones[7].position);
        DrawLineOverlay(leftHandBones[7].position, leftHandBones[8].position);

        DrawLineOverlay(leftHandBones[9].position, leftHandBones[10].position);
        DrawLineOverlay(leftHandBones[10].position, leftHandBones[11].position);

        DrawLineOverlay(leftHandBones[12].position, leftHandBones[13].position);
        DrawLineOverlay(leftHandBones[13].position, leftHandBones[14].position);

        DrawLineOverlay(leftHandBones[0].position, leftHandBones[3].position);
        DrawLineOverlay(leftHandBones[3].position, leftHandBones[6].position);
        DrawLineOverlay(leftHandBones[6].position, leftHandBones[9].position);
        DrawLineOverlay(leftHandBones[0].position, leftHandBones[12].position);

        DrawLineOverlay(rightHandBones[0].position, rightHandBones[1].position);
        DrawLineOverlay(rightHandBones[1].position, rightHandBones[2].position);

        DrawLineOverlay(rightHandBones[3].position, rightHandBones[4].position);
        DrawLineOverlay(rightHandBones[4].position, rightHandBones[5].position);

        DrawLineOverlay(rightHandBones[6].position, rightHandBones[7].position);
        DrawLineOverlay(rightHandBones[7].position, rightHandBones[8].position);

        DrawLineOverlay(rightHandBones[9].position, rightHandBones[10].position);
        DrawLineOverlay(rightHandBones[10].position, rightHandBones[11].position);

        DrawLineOverlay(rightHandBones[12].position, rightHandBones[13].position);
        DrawLineOverlay(rightHandBones[13].position, rightHandBones[14].position);

        DrawLineOverlay(rightHandBones[0].position, rightHandBones[3].position);
        DrawLineOverlay(rightHandBones[3].position, rightHandBones[6].position);
        DrawLineOverlay(rightHandBones[6].position, rightHandBones[9].position);
        DrawLineOverlay(rightHandBones[0].position, rightHandBones[12].position);

        DrawLineOverlay(fullBodyBipedIK.references.rightHand.position, rightHandBones[6].position);
        DrawLineOverlay(fullBodyBipedIK.references.leftHand.position, leftHandBones[6].position);
        DrawLineOverlay(fullBodyBipedIK.references.rightHand.position, rightHandBones[12].position);
        DrawLineOverlay(fullBodyBipedIK.references.leftHand.position, leftHandBones[12].position);
    }

    private void DrawSphereOverlay(Vector3 position)
    {
        float size = 0.05f;
        Handles.color = Color.cyan;
        Handles.SphereHandleCap(0, position, Quaternion.identity, size, EventType.Repaint);
    }

    private void DrawLineOverlay(Vector3 start, Vector3 end)
    {
        Handles.color = Color.cyan;
        Handles.DrawLine(start, end, 3f);
    }
}

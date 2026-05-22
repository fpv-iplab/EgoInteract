using System.Collections.Generic;
using UnityEngine;

public class Hand : MonoBehaviour
{
    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public AgentManager agentManager;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public HandPoseRecorder poseRecorder;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public HandCollisionManager collisionManager;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GraspControllerBase graspController;

    public Finger index,
        middle,
        ring,
        pinky,
        thumb;
    public bool isLeftHand = false;

    // Utility array to iterate over all fingers
    public IEnumerable<Finger> Fingers
    {
        get
        {
            yield return index;
            yield return middle;
            yield return ring;
            yield return pinky;
            yield return thumb;
        }
    }

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GameObject wrist;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GameObject palm;

    [HideInInspector]
    public float closeHandBlend = 0f;

    [HideInInspector]
    public float distanceBetweenWristAndPalm = 0.0f;

    public bool debugMode = false;

    [HideInInspector]
    public bool initialized = false;

    public void Init()
    {
        poseRecorder = GetComponent<HandPoseRecorder>();
        if (poseRecorder == null)
        {
            poseRecorder = gameObject.AddComponent<HandPoseRecorder>();
        }
        poseRecorder.hand = this;
        collisionManager = GetComponent<HandCollisionManager>();
        if (collisionManager == null)
        {
            collisionManager = gameObject.AddComponent<HandCollisionManager>();
        }
        collisionManager.hand = this;
        graspController = GetComponent<GraspControllerBase>();
        if (graspController == null)
        {
            Debug.LogWarning("No GraspControllerBase derived component found on Hand.");
            return;
        }

        graspController.hand = this;
        graspController.handCollisionManager = collisionManager;

        wrist = gameObject;

        GenerateFingerColliders();
        InitFingers();
        InitPalm();

        collisionManager.Init();
        poseRecorder.RecordOpenPose();
        poseRecorder.GenerateClosedPose();
        poseRecorder.RecordClosedPose();

        OpenHand();

        distanceBetweenWristAndPalm = Vector3.Distance(
            wrist.transform.position,
            palm.transform.position
        );

        initialized = true;
    }

    public void OpenHand()
    {
        closeHandBlend = 0f;
        index.SetBlendWeight(0f);
        middle.SetBlendWeight(0f);
        ring.SetBlendWeight(0f);
        pinky.SetBlendWeight(0f);
        thumb.SetBlendWeight(0f);
        BlendPoses();
    }

    public void CloseHand()
    {
        closeHandBlend = 1f;
        index.SetBlendWeight(1f);
        middle.SetBlendWeight(1f);
        ring.SetBlendWeight(1f);
        pinky.SetBlendWeight(1f);
        thumb.SetBlendWeight(1f);
        BlendPoses();
    }

    /// <summary>
    /// Blends the hand poses based on the specified finger type and bone index.
    /// </summary>
    /// <param name="fingerType"></param>
    /// <param name="fingerBoneIndex"></param>
    public void BlendPoses(FingerType fingerType = FingerType.None, int fingerBoneIndex = -1)
    {
        if (poseRecorder.openPose == null || poseRecorder.closedPose == null)
            return;

        if (fingerType == FingerType.None)
        {
            foreach (var finger in Fingers)
            {
                finger.SetBlendWeight(closeHandBlend);
                for (
                    int fingerBoneIndexIter = 0;
                    fingerBoneIndexIter < finger.bones.Length;
                    fingerBoneIndexIter++
                )
                {
                    if (fingerBoneIndex == -1 || fingerBoneIndex == fingerBoneIndexIter)
                        BlendPoseRecursive(finger, finger.bones[fingerBoneIndexIter]);
                }
            }
        }
        else
        {
            Finger finger = GetFingerByType(fingerType);
            for (
                int fingerBoneIndexIter = 0;
                fingerBoneIndexIter < finger.bones.Length;
                fingerBoneIndexIter++
            )
            {
                if (fingerBoneIndex == -1 || fingerBoneIndex == fingerBoneIndexIter)
                    BlendPoseRecursive(finger, finger.bones[fingerBoneIndexIter]);
            }
        }
    }

    private void BlendPoseRecursive(Finger finger, Transform bone)
    {
        int idxOpen = poseRecorder.openPose.boneNames.IndexOf(bone.name);
        int idxClosed = poseRecorder.closedPose.boneNames.IndexOf(bone.name);

        float blend = finger.GetBlendFromBone(bone);
        if (
            idxOpen >= 0
            && idxOpen < poseRecorder.openPose.localRotations.Count
            && idxClosed >= 0
            && idxClosed < poseRecorder.closedPose.localRotations.Count
        )
        {
            Quaternion openRot = poseRecorder.openPose.localRotations[idxOpen];
            Quaternion closedRot = poseRecorder.closedPose.localRotations[idxClosed];
            bone.localRotation = Quaternion.Slerp(openRot, closedRot, blend);
        }
    }

    public Finger GetFingerByType(FingerType type)
    {
        foreach (var finger in Fingers)
        {
            if (finger.fingerType == type)
                return finger;
        }
        return null;
    }

    public FingerType GetFingerTypeByBone(Transform bone)
    {
        foreach (var finger in Fingers)
        {
            foreach (var b in finger.bones)
            {
                if (b == bone)
                    return finger.fingerType;
            }
            if (finger.tip == bone)
                return finger.fingerType;
        }
        return FingerType.None;
    }

    public FingerType GetFingerTypeByName(string boneName)
    {
        foreach (var finger in Fingers)
        {
            foreach (var b in finger.bones)
            {
                // add condition for collider bones
                if (b.name == boneName || b.name + "_collider" == boneName)
                    return finger.fingerType;
            }
            if (finger.tip.name == boneName)
                return finger.fingerType;
        }
        return FingerType.None;
    }

    public Transform GetBoneByIndex(FingerType fingerType, int boneIndex)
    {
        Finger finger = GetFingerByType(fingerType);
        if (finger != null && boneIndex >= 0 && boneIndex < finger.bones.Length)
        {
            return finger.bones[boneIndex];
        }
        return null;
    }

    public Transform GetTipByFingerType(FingerType fingerType)
    {
        Finger finger = GetFingerByType(fingerType);
        if (finger != null)
        {
            return finger.tip;
        }
        return null;
    }

    private void GenerateFingerColliders()
    {
        string[] handBoneNames = isLeftHand
            ? HandBones.HandLeftBoneNames
            : HandBones.HandRightBoneNames;

        foreach (string _fingerName in handBoneNames)
        {
            Transform finger = UtilsFunctions.FindDeepChild(transform, _fingerName);

            Transform _nextFinger = finger.childCount > 0 ? finger.GetChild(0) : null;

            string _nextFingerName = _nextFinger != null ? _nextFinger.name : null;

            // Check if the next finger is the tip
            if (_nextFingerName.Contains("tip"))
            {
                Vector3 fingerTipPosition = CalculateFingerTip(
                    finger,
                    finger.parent // Assuming the parent is the second last joint
                );

                // Posiziona il collider nel joint (punto di partenza)
                _nextFinger.position = fingerTipPosition;
            }

            Transform nextFinger = UtilsFunctions.FindDeepChild(transform, _nextFingerName);

            // create a gameobject with a CapsuleCollider if it doesn't exist
            Transform fingerColliderObject = UtilsFunctions.FindDeepChild(
                finger,
                finger.name + "_collider"
            );
            CapsuleCollider collider;
            if (fingerColliderObject == null)
            {
                fingerColliderObject = new GameObject(finger.name + "_collider").transform;
                fingerColliderObject.SetParent(finger.transform);
                fingerColliderObject.gameObject.AddComponent<CapsuleCollider>();
            }

            fingerColliderObject.position = finger.position;
            Vector3 dir = (nextFinger.position - finger.position).normalized;

            // Orienta il collider con l'asse X verso il joint 1
            fingerColliderObject.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            fingerColliderObject.right = dir; // Questo allinea l'asse X locale nella direzione desiderata

            collider = fingerColliderObject.GetComponent<CapsuleCollider>();
            collider.includeLayers = (1 << 7) | (1 << 12);

            // Cambia la direzione del collider sull'asse X invece che Y
            float distance = Vector3.Distance(finger.position, nextFinger.position);
            collider.direction = 0; // 0 = X-axis, 1 = Y-axis, 2 = Z-axis
            collider.height = distance;
            collider.radius = 0.01f;

            // Sposta il centro del collider lungo l'asse X
            collider.center = new Vector3(distance / 2f, 0, 0);
        }
    }

    private Vector3 CalculateFingerTip(Transform lastJoint, Transform secondLastJoint)
    {
        // Calcola la direzione dal penultimo all'ultimo joint
        Vector3 direction = (lastJoint.position - secondLastJoint.position).normalized;

        // Stima la lunghezza del segmento finale (puoi calibrare questo valore)
        float tipLength = Vector3.Distance(lastJoint.position, secondLastJoint.position);

        // Calcola la posizione del tip
        Vector3 tipPosition = lastJoint.position + (direction * tipLength);

        return tipPosition;
    }

    private void InitFingers()
    {
        string[] handBoneNames = isLeftHand
            ? HandBones.HandLeftBoneNames
            : HandBones.HandRightBoneNames;

        index = new Finger();
        index.fingerType = FingerType.Index;
        index.bones = new Transform[3];
        index.bones[0] = UtilsFunctions.FindDeepChild(transform, handBoneNames[0]);
        index.bones[1] = UtilsFunctions.FindDeepChild(transform, handBoneNames[1]);
        index.bones[2] = UtilsFunctions.FindDeepChild(transform, handBoneNames[2]);
        // Replace the last digit with "_tip" to get the tip bone name
        index.tip = UtilsFunctions.FindDeepChild(transform, handBoneNames[2].Replace("3", "_tip"));
        index.RecordOpenPose();

        middle = new Finger();
        middle.fingerType = FingerType.Middle;
        middle.bones = new Transform[3];
        middle.bones[0] = UtilsFunctions.FindDeepChild(transform, handBoneNames[3]);
        middle.bones[1] = UtilsFunctions.FindDeepChild(transform, handBoneNames[4]);
        middle.bones[2] = UtilsFunctions.FindDeepChild(transform, handBoneNames[5]);
        middle.tip = UtilsFunctions.FindDeepChild(transform, handBoneNames[5].Replace("3", "_tip"));
        middle.RecordOpenPose();

        pinky = new Finger();
        pinky.fingerType = FingerType.Pinky;
        pinky.bones = new Transform[3];
        pinky.bones[0] = UtilsFunctions.FindDeepChild(transform, handBoneNames[6]);
        pinky.bones[1] = UtilsFunctions.FindDeepChild(transform, handBoneNames[7]);
        pinky.bones[2] = UtilsFunctions.FindDeepChild(transform, handBoneNames[8]);
        pinky.tip = UtilsFunctions.FindDeepChild(transform, handBoneNames[8].Replace("3", "_tip"));
        pinky.RecordOpenPose();

        ring = new Finger();
        ring.fingerType = FingerType.Ring;
        ring.bones = new Transform[3];
        ring.bones[0] = UtilsFunctions.FindDeepChild(transform, handBoneNames[9]);
        ring.bones[1] = UtilsFunctions.FindDeepChild(transform, handBoneNames[10]);
        ring.bones[2] = UtilsFunctions.FindDeepChild(transform, handBoneNames[11]);
        ring.tip = UtilsFunctions.FindDeepChild(transform, handBoneNames[11].Replace("3", "_tip"));
        ring.RecordOpenPose();

        thumb = new Finger();
        thumb.fingerType = FingerType.Thumb;
        thumb.bones = new Transform[3];
        thumb.bones[0] = UtilsFunctions.FindDeepChild(transform, handBoneNames[12]);
        thumb.bones[1] = UtilsFunctions.FindDeepChild(transform, handBoneNames[13]);
        thumb.bones[2] = UtilsFunctions.FindDeepChild(transform, handBoneNames[14]);
        thumb.tip = UtilsFunctions.FindDeepChild(transform, handBoneNames[14].Replace("3", "_tip"));
        thumb.RecordOpenPose();
    }

    private void InitPalm()
    {
        if (palm == null)
        {
            palm = new GameObject(isLeftHand ? "LeftPalm" : "RightPalm");
            palm.transform.SetParent(transform);
        }

        if (index == null || pinky == null || wrist == null || palm == null)
            return;

        Vector3 indexPos = index.bones[0].position;
        Vector3 pinkyPos = pinky.bones[0].position;
        Vector3 wristPos = wrist.transform.position;

        // Calcola la posizione del palmo come il centro del triangolo formato da indice, mignolo e polso
        Vector3 palmPosition = (indexPos + pinkyPos + wristPos) / 3f;
        palm.transform.position = palmPosition;

        // Orienta il palmo in modo che la sua y sia la z del polso
        Vector3 wristForward = wrist.transform.right;
        Vector3 wristUp = wrist.transform.up;
        palm.transform.rotation = Quaternion.LookRotation(wristForward, -wristUp);

        // Aggiungi un BoxCollider al palmo
        BoxCollider palmCollider = palm.GetComponent<BoxCollider>();
        if (palmCollider == null)
        {
            palmCollider = palm.AddComponent<BoxCollider>();
        }
        palmCollider.includeLayers = (1 << 7) | (1 << 12);
        palmCollider.size = new Vector3(
            Vector3.Distance(indexPos, pinkyPos),
            0.02f,
            Vector3.Distance(wristPos, (indexPos + pinkyPos) / 2f)
        );
    }

    private void OnDrawGizmos()
    {
        if (!debugMode)
            return;
        Gizmos.color = Color.cyan;
        DrawBonesRecursive(index);
        DrawBonesRecursive(middle);
        DrawBonesRecursive(ring);
        DrawBonesRecursive(pinky);
        DrawBonesRecursive(thumb);

        Gizmos.DrawLine(index.bones[0].position, thumb.bones[0].position);
        Gizmos.DrawLine(index.bones[0].position, middle.bones[0].position);
        Gizmos.DrawLine(middle.bones[0].position, ring.bones[0].position);
        Gizmos.DrawLine(ring.bones[0].position, pinky.bones[0].position);
        Gizmos.DrawLine(wrist.transform.position, thumb.bones[0].position);
        Gizmos.DrawLine(wrist.transform.position, pinky.bones[0].position);
        Gizmos.DrawSphere(wrist.transform.position, 0.003f);
    }

    private void DrawBonesRecursive(Finger finger)
    {
        if (finger.bones == null || finger.bones.Length == 0)
            return;

        for (int i = 0; i < finger.bones.Length; i++)
        {
            Gizmos.DrawSphere(finger.bones[i].position, 0.002f);
            if (
                i < finger.bones.Length - 1
                && finger.bones[i] != null
                && finger.bones[i + 1] != null
            )
            {
                Gizmos.DrawLine(finger.bones[i].position, finger.bones[i + 1].position);
            }
            if (i == finger.bones.Length - 1 && finger.tip != null)
            {
                Gizmos.DrawLine(finger.bones[i].position, finger.tip.position);
                Gizmos.DrawSphere(finger.tip.position, 0.002f);
            }
        }
    }
}

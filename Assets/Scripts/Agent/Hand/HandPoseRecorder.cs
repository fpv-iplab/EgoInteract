using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(Hand))]
public class HandPoseRecorder : MonoBehaviour
{
    public Hand hand;
    public HandPoseData openPose; // posa mano aperta
    public HandPoseData closedPose; // posa mano chiusa

    public bool debugMode = false;

    public void GenerateClosedPose()
    {
        hand.OpenHand();
        int maxAttempts = 20;
        float step = 2.5f;
        float maxRot = 30f;
        float offsetZ = 0;

        for (int i = 0; i < maxAttempts; i++)
        {
            // Start from middle finger
            hand.middle.boneRotationControl[0].rotationSlider = new Vector3(0, 0, 110f - offsetZ);
            hand.middle.boneRotationControl[0].Rotate();
            hand.middle.boneRotationControl[1].rotationSlider = new Vector3(0, 0, 90f);
            hand.middle.boneRotationControl[1].Rotate();
            hand.middle.boneRotationControl[2].rotationSlider = new Vector3(0, 0, 80f);
            hand.middle.boneRotationControl[2].Rotate();

            bool overlapped = hand.collisionManager.CheckCollinsionBetweenFingerAndPalmInEditor(
                FingerType.Middle
            );
            if (overlapped)
                offsetZ += step;
            else
                break;
        }

        float offsetY = 0;
        int direction = -1 * (hand.isLeftHand ? -1 : 1);
        offsetZ = 0;
        // Then index finger, try some times to avoid collisions
        for (int i = 0; i <= maxAttempts; i++)
        {
            hand.index.boneRotationControl[0].rotationSlider = new Vector3(
                0,
                (maxRot - offsetY) * direction,
                110f - offsetZ
            );
            hand.index.boneRotationControl[0].Rotate();

            hand.index.boneRotationControl[1].rotationSlider = new Vector3(0, 0, 90f);
            hand.index.boneRotationControl[1].Rotate();

            hand.index.boneRotationControl[2].rotationSlider = new Vector3(0, 0, 80f);
            hand.index.boneRotationControl[2].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Index,
                FingerType.Middle
            );

            bool overlappedPalm = hand.collisionManager.CheckCollinsionBetweenFingerAndPalmInEditor(
                FingerType.Index
            );

            if (overlapped)
                offsetY += step;
            if (overlappedPalm)
                offsetZ += step;
            if (!overlapped && !overlappedPalm)
                break;
        }

        // Then ring finger
        for (int i = 0; i <= maxAttempts; i++)
        {
            hand.ring.boneRotationControl[0].rotationSlider = new Vector3(
                0,
                (maxRot - offsetY) * direction,
                110f - offsetZ
            );
            hand.ring.boneRotationControl[0].Rotate();

            hand.ring.boneRotationControl[1].rotationSlider = new Vector3(0, 0, 90f);
            hand.ring.boneRotationControl[1].Rotate();

            hand.ring.boneRotationControl[2].rotationSlider = new Vector3(0, 0, 80f);
            hand.ring.boneRotationControl[2].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Middle,
                FingerType.Ring
            );
            bool overlappedPalm = hand.collisionManager.CheckCollinsionBetweenFingerAndPalmInEditor(
                FingerType.Ring
            );

            if (overlapped)
                offsetY += step;
            if (overlappedPalm)
                offsetZ += step;
            if (!overlapped && !overlappedPalm)
                break;
        }

        offsetY = 0;
        offsetZ = 0;
        direction = 1 * (hand.isLeftHand ? -1 : 1);
        // pinky finger
        for (int i = 0; i <= maxAttempts; i++)
        {
            hand.pinky.boneRotationControl[0].rotationSlider = new Vector3(
                0,
                (maxRot - offsetY) * direction,
                110f - offsetZ
            );
            hand.pinky.boneRotationControl[0].Rotate();

            hand.pinky.boneRotationControl[1].rotationSlider = new Vector3(0, 0, 90f);
            hand.pinky.boneRotationControl[1].Rotate();

            hand.pinky.boneRotationControl[2].rotationSlider = new Vector3(0, 0, 80f);
            hand.pinky.boneRotationControl[2].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Ring,
                FingerType.Pinky,
                startFromIndex: 1
            );
            bool overlappedPalm = hand.collisionManager.CheckCollinsionBetweenFingerAndPalmInEditor(
                FingerType.Pinky
            );

            if (overlapped)
                offsetY += step;
            if (overlappedPalm)
                offsetZ += step;
            if (!overlapped && !overlappedPalm)
                break;
        }

        // Thumb first bone
        maxRot = 50f;
        offsetY = 0;
        direction = -1 * (hand.isLeftHand ? -1 : 1);
        for (int i = 0; i <= maxAttempts; i++)
        {
            hand.thumb.boneRotationControl[0].rotationSlider = new Vector3(
                0,
                (maxRot - offsetY) * direction,
                0
            );
            hand.thumb.boneRotationControl[0].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Thumb,
                FingerType.Index
            );

            if (overlapped)
                offsetY += step;
            else
                break;
        }

        // Thumb fist bone z, start very far then closed untile collision is detected
        offsetZ = 100f;
        for (int i = 0; i <= maxAttempts; i++)
        {
            hand.thumb.boneRotationControl[0].rotationSlider = new Vector3(
                0,
                (maxRot - offsetY) * direction,
                offsetZ
            );
            hand.thumb.boneRotationControl[0].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Thumb,
                FingerType.Index
            );

            // If collision, step back
            if (overlapped)
            {
                offsetY += step;
                hand.thumb.boneRotationControl[0].rotationSlider = new Vector3(
                    0,
                    (maxRot - offsetY) * direction,
                    offsetZ
                );
                hand.thumb.boneRotationControl[0].Rotate();
                break;
            }
            else
                offsetZ -= step;
        }

        // Thumb last bone
        maxRot = 90f;
        while (offsetZ <= maxRot)
        {
            hand.thumb.boneRotationControl[2].rotationSlider = new Vector3(0, 0, offsetZ);
            hand.thumb.boneRotationControl[2].Rotate();

            bool overlapped = hand.collisionManager.CheckCollisionBetweenFingersInEditor(
                FingerType.Thumb,
                FingerType.Index
            );

            if (!overlapped)
                offsetZ += step;
            else
                break;
        }
    }

    // Registra la posa corrente e la salva come posa aperta
    public void RecordOpenPose()
    {
        openPose = new HandPoseData();
        RecordBoneRecursive(transform, openPose);
        hand.index.RecordOpenPose();
        hand.middle.RecordOpenPose();
        hand.ring.RecordOpenPose();
        hand.pinky.RecordOpenPose();
        hand.thumb.RecordOpenPose();
    }

    // Registra la posa corrente e la salva come posa chiusa
    public void RecordClosedPose()
    {
        closedPose = new HandPoseData();
        RecordBoneRecursive(transform, closedPose);
    }

    // Funzione ricorsiva per registrare ossa e rotazioni in una HandPoseData
    private void RecordBoneRecursive(Transform bone, HandPoseData poseData)
    {
        // Check if the bone is in the fingers
        foreach (var finger in hand.Fingers)
        {
            if (finger.IsBoneInFinger(bone))
            {
                poseData.fingerTypes.Add(finger.fingerType);
                poseData.boneNames.Add(bone.name);
                poseData.localRotations.Add(bone.localRotation);

                break;
            }
        }

        foreach (Transform child in bone)
        {
            RecordBoneRecursive(child, poseData);
        }
    }

    // Metodo per applicare una posa salvata
    public void ApplyPose(HandPoseData poseData)
    {
        if (poseData == null || poseData.boneNames.Count == 0)
            return;

        ApplyPoseRecursive(transform, poseData);
    }

    private void ApplyPoseRecursive(Transform bone, HandPoseData poseData)
    {
        int index = poseData.boneNames.IndexOf(bone.name);
        if (index >= 0 && index < poseData.localRotations.Count)
        {
            bone.localRotation = poseData.localRotations[index];
        }

        foreach (Transform child in bone)
        {
            ApplyPoseRecursive(child, poseData);
        }
    }

    public void ApplyOpenPose()
    {
        ApplyPose(openPose);
        if (debugMode)
            Debug.Log("Open pose applied");
    }

    public void ApplyClosedPose()
    {
        ApplyPose(closedPose);
        if (debugMode)
            Debug.Log("Closed pose applied");
    }

    private void Reset()
    {
        hand = GetComponent<Hand>();
    }
}

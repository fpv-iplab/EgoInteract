using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.XR;

[RequireComponent(typeof(Hand))]
public abstract class GraspControllerBase : MonoBehaviour
{
    private enum BoneCollisionState
    {
        NotColliding,
        Colliding,
        Adjusting,
        Done,
    }

    [HideInInspector]
    public Hand hand;

    [HideInInspector]
    public HandCollisionManager handCollisionManager;

    public Transform currentTargetObject;
    public Collider[] currentTargetColliders;

    public bool debugMode = false;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public bool showBoneGizmos = false;

    public GraspState graspState = GraspState.Idle;

    public float closeStep = 0.1f;
    public float openStep = 0.005f;

    public float maxTime = 5f;

    private UniformSampler uniformSampler;

    protected void OnValidate()
    {
        if (currentTargetObject != null)
            currentTargetColliders = currentTargetObject.GetComponentsInChildren<Collider>();
    }

    private void Awake()
    {
        HOIScenario.OnIterationStartEvent += OnIterationStart;
        HOIScenario.OnIterationEndEvent += OnIterationEnd;
        uniformSampler = new UniformSampler(0.3f, 0.7f);
    }

    void OnDestroy()
    {
        HOIScenario.OnIterationStartEvent -= OnIterationStart;
        HOIScenario.OnIterationEndEvent -= OnIterationEnd;
        StopAllCoroutines();
    }

    /// <summary>
    /// Resets the grasp controller at the start of each iteration
    /// </summary>
    protected void OnIterationStart()
    {
        StopAllCoroutines();
        graspState = GraspState.Idle;
        hand.OpenHand();
    }

    /// <summary>
    /// Resets the grasp controller at the end of each iteration
    /// </summary>
    protected void OnIterationEnd()
    {
        StopAllCoroutines();
        graspState = GraspState.Idle;
        hand.OpenHand();
    }

    /// <summary>
    /// Initializes the hand position before starting the grasp
    /// </summary>
    public abstract void InitHandPosition();

    /// <summary>
    /// Preprocesses the grasp on the target object
    /// </summary>
    /// <param name="targetObject"></param>
    public void PreprocessGrasp(GameObject targetObject)
    {
        hand.OpenHand();
        currentTargetObject = targetObject.transform;
        currentTargetColliders = targetObject.GetComponentsInChildren<Collider>();
        StartCoroutine(CheckElapsedTimeRoutine());
    }

    /// <summary>
    /// Executes the grasp on the target object
    /// </summary>
    /// <param name="targetObject"></param>
    public void Grasp(GameObject targetObject = null)
    {
        if (!Application.isPlaying)
            Debug.LogWarning("Grasp can be called only in Play mode");
        if (graspState == GraspState.Grasping)
        {
            StopAllCoroutines();
            graspState = GraspState.Idle;
        }

        if (targetObject == null)
        {
            if (currentTargetObject == null)
            {
                Debug.LogWarning("No target object assigned for grasping.");
                return;
            }
            targetObject = currentTargetObject.gameObject;
        }

        PreprocessGrasp(targetObject);
        graspState = GraspState.Grasping;
        GraspImpl(targetObject);
    }

    /// <summary>
    /// Implements the grasp on the target object
    /// </summary>
    /// <param name="targetObject"></param>
    protected abstract void GraspImpl(GameObject targetObject);

    /// <summary>
    /// Grasp coroutine implementation
    /// </summary>
    /// <returns></returns>
    protected virtual IEnumerator GraspCoroutine()
    {
        // open the hand
        hand.OpenHand();
        yield return new WaitForFixedUpdate();

        Vector3 direction = Vector3.zero;
        Transform palmTransform = hand.palm.transform;
        Vector3 closestTargetPosition = GetClosestPointOnTarget(palmTransform.position);

        float maxDistance = Vector3.Distance(palmTransform.position, closestTargetPosition);
        float movedDistance = 0f;
        float minStep = 0.005f;
        float step;

        while (!hand.collisionManager.IsAnyFingerColliding() && movedDistance < maxDistance)
        {
            closestTargetPosition = GetClosestPointOnTarget(palmTransform.position);
            direction = (closestTargetPosition - palmTransform.position).normalized;

            step = Math.Max(
                Vector3.Distance(palmTransform.position, closestTargetPosition) * 0.9f,
                minStep
            );
            Vector3 move = direction * step;
            hand.transform.position += move;
            movedDistance += step;

            yield return new WaitForFixedUpdate();
        }

        // step back if collision detected
        while (hand.collisionManager.IsAnyFingerColliding())
        {
            hand.transform.position -= direction * minStep;
            yield return new WaitForFixedUpdate();
        }

        // Start to close fingers
        // TODO: qui uso lenght dell'indice solamente per il ciclo, va cambiato

        BoneCollisionState[] indexStates = new BoneCollisionState[hand.index.bones.Length];
        BoneCollisionState[] middleStates = new BoneCollisionState[hand.middle.bones.Length];
        BoneCollisionState[] ringStates = new BoneCollisionState[hand.ring.bones.Length];
        BoneCollisionState[] pinkyStates = new BoneCollisionState[hand.pinky.bones.Length];
        BoneCollisionState[] thumbStates = new BoneCollisionState[hand.thumb.bones.Length];

        while (true)
        {
            for (int i = 0; i < hand.index.bones.Length; i++)
            {
                indexStates[i] = UpdateCollisionState(
                    hand.index,
                    hand.index.bones[i],
                    GetBoneChildren(hand.index, hand.index.bones[i]),
                    i,
                    indexStates
                );
            }
            for (int i = 0; i < hand.middle.bones.Length; i++)
            {
                middleStates[i] = UpdateCollisionState(
                    hand.middle,
                    hand.middle.bones[i],
                    GetBoneChildren(hand.middle, hand.middle.bones[i]),
                    i,
                    middleStates
                );
            }
            for (int i = 0; i < hand.ring.bones.Length; i++)
            {
                ringStates[i] = UpdateCollisionState(
                    hand.ring,
                    hand.ring.bones[i],
                    GetBoneChildren(hand.ring, hand.ring.bones[i]),
                    i,
                    ringStates
                );
            }
            for (int i = 0; i < hand.pinky.bones.Length; i++)
            {
                pinkyStates[i] = UpdateCollisionState(
                    hand.pinky,
                    hand.pinky.bones[i],
                    GetBoneChildren(hand.pinky, hand.pinky.bones[i]),
                    i,
                    pinkyStates
                );
            }
            for (int i = 0; i < hand.thumb.bones.Length; i++)
            {
                thumbStates[i] = UpdateCollisionState(
                    hand.thumb,
                    hand.thumb.bones[i],
                    GetBoneChildren(hand.thumb, hand.thumb.bones[i]),
                    i,
                    thumbStates
                );
            }

            yield return new WaitForFixedUpdate();

            if (
                AllStatesAreDone(indexStates)
                && AllStatesAreDone(middleStates)
                && AllStatesAreDone(ringStates)
                && AllStatesAreDone(pinkyStates)
                && AllStatesAreDone(thumbStates)
            )
                break;
        }

        graspState = IsGraspSuccessful();
    }

    /// <summary>
    /// Releases the object on a surface at the candidate position
    /// </summary>
    /// <param name="targetObject"></param>
    /// <param name="candidatePosition"></param>
    /// <returns></returns>
    public abstract IEnumerator ReleaseOnSurface(
        GameObject targetObject,
        Vector3 candidatePosition
    );

    /// <summary>
    /// Checks if the grasp was successful
    /// </summary>
    /// <returns></returns>s
    protected GraspState IsGraspSuccessful()
    {
        float thresholdDistance = 0.015f;

        Vector3 indexPos = GetClosestPointOnBoneToTarget(
            hand.index.bones[hand.index.bones.Length - 1],
            out float indexDist
        );
        Vector3 middlePos = GetClosestPointOnBoneToTarget(
            hand.middle.bones[hand.middle.bones.Length - 1],
            out float middleDist
        );
        Vector3 ringPos = GetClosestPointOnBoneToTarget(
            hand.ring.bones[hand.ring.bones.Length - 1],
            out float ringDist
        );
        Vector3 pinkyPos = GetClosestPointOnBoneToTarget(
            hand.pinky.bones[hand.pinky.bones.Length - 1],
            out float pinkyDist
        );
        Vector3 thumbPos = GetClosestPointOnBoneToTarget(
            hand.thumb.bones[hand.thumb.bones.Length - 1],
            out float thumbDist
        );

        if (thumbDist > thresholdDistance)
            return GraspState.Failed;

        Vector3 centroid = (indexPos + middlePos + ringPos + pinkyPos + thumbPos) / 5f;
        Vector3 graspCenter = centroid;

        Vector3 dirToThumb = (thumbPos - graspCenter).normalized;
        int validOpposingFingers = 0;

        // Aggiungiamo il pollice alla funzione per poter lanciare il raggio
        bool IsFingerGripping(Vector3 fingerPos, float fingerDist)
        {
            if (fingerDist > thresholdDistance)
                return false;

            Vector3 dirToFinger = (fingerPos - graspCenter).normalized;
            float oppositionDot = Vector3.Dot(dirToThumb, dirToFinger);

            // Se le dita sono in posizione di opposizione
            if (oppositionDot < 0.2f)
            {
                Collider[] targetColliders = currentTargetObject.GetComponents<Collider>();

                if (targetColliders.Length > 0)
                {
                    // Usiamo Linecast per vedere se la linea retta tra pollice e dito attraversa qualcosa
                    if (Physics.Linecast(thumbPos, fingerPos, out RaycastHit hit))
                    {
                        // Controlliamo se ciò che abbiamo colpito è proprio l'oggetto che vogliamo afferrare
                        foreach (var collider in targetColliders)
                        {
                            if (hit.collider == collider)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        if (IsFingerGripping(indexPos, indexDist))
            validOpposingFingers++;
        if (IsFingerGripping(middlePos, middleDist))
            validOpposingFingers++;
        if (IsFingerGripping(ringPos, ringDist))
            validOpposingFingers++;
        if (IsFingerGripping(pinkyPos, pinkyDist))
            validOpposingFingers++;

        // Se almeno un dito fa opposizione al pollice E c'è l'oggetto in mezzo (confermato dal Linecast)
        if (validOpposingFingers >= 1)
        {
            return GraspState.Success;
        }

        return GraspState.Failed;
    }

    private bool AllStatesAreDone(BoneCollisionState[] states)
    {
        foreach (var state in states)
        {
            if (state != BoneCollisionState.Done)
                return false;
        }
        return true;
    }

    private BoneCollisionState UpdateCollisionState(
        Finger finger,
        Transform bone,
        Transform[] boneChildren,
        int boneIndex,
        BoneCollisionState[] currentStates
    )
    {
        bool isColliding = hand.collisionManager.IsBoneFingerColliding(bone);
        foreach (var boneChild in boneChildren)
        {
            if (hand.collisionManager.IsBoneFingerColliding(boneChild))
                isColliding = true;
        }

        // if the previous bone is not done yet, skip this one
        if (boneIndex > 0 && currentStates[boneIndex - 1] != BoneCollisionState.Done)
            currentStates[boneIndex] = BoneCollisionState.NotColliding;

        switch (currentStates[boneIndex])
        {
            case BoneCollisionState.NotColliding:
                // the bone is already colliding switch to Colliding state
                if (isColliding)
                    return BoneCollisionState.Colliding;

                // the bone is maximally closed, switch to Adjusting state
                if (finger.GetBlendFromBone(bone) >= 1f)
                {
                    finger.SetBlendWeight(uniformSampler.Sample(), boneIndex);
                    hand.BlendPoses(finger.fingerType, boneIndex);
                    return BoneCollisionState.Done;
                }
                // close the bone a bit more
                finger.SetBlendWeight(finger.GetBlendFromBone(bone) + closeStep, boneIndex);
                hand.BlendPoses(finger.fingerType, boneIndex);

                // remain in NotColliding state
                return BoneCollisionState.NotColliding;

            case BoneCollisionState.Colliding:
                // the bone is maximally open or is not colliding anymore, switch to Done state
                if (finger.GetBlendFromBone(bone) <= 0f || !isColliding)
                    return BoneCollisionState.Done;

                // open the bone a bit more
                finger.SetBlendWeight(finger.GetBlendFromBone(bone) - openStep, boneIndex);
                hand.BlendPoses(finger.fingerType, boneIndex);

                return BoneCollisionState.Colliding;

            case BoneCollisionState.Adjusting:
                if (isColliding)
                    return BoneCollisionState.Colliding;
                else
                    return BoneCollisionState.Done;

            case BoneCollisionState.Done:
                // do nothing
                break;
        }
        return currentStates[boneIndex];
    }

    private Transform[] GetBoneChildren(Finger finger, Transform bone)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform b in finger.bones)
        {
            if (UtilsFunctions.IsAParentRecursive(bone, b))
                children.Add(b);
        }
        return children.ToArray();
    }

    private Vector3 GetClosestPointOnTarget(Vector3 palmPosition)
    {
        Vector3 closestTargetPosition = currentTargetObject.transform.position; // fallback

        float minDistance = float.MaxValue;
        foreach (var col in currentTargetColliders)
        {
            Vector3 pointOnCol = col.ClosestPoint(palmPosition);

            float dist = Vector3.Distance(palmPosition, pointOnCol);
            if (dist < minDistance && dist > 0f)
            {
                minDistance = dist;
                closestTargetPosition = pointOnCol;
            }
        }

        return closestTargetPosition;
    }

    private Vector3 GetClosestPointOnBoneToTarget(Transform bone, out float distance)
    {
        Collider boneCollider = hand.collisionManager.GetColliderByBone(bone);
        Vector3 closestPointOnBone = bone.position; // fallback

        float minDistance = float.MaxValue;
        foreach (var col in currentTargetColliders)
        {
            UtilsFunctions.GetClosestPointsBetweenColliders(
                boneCollider,
                col,
                out Vector3 pointOnBone,
                out Vector3 pointOnCol
            );

            float dist = Vector3.Distance(pointOnBone, pointOnCol);
            if (dist < minDistance && dist > 0f)
            {
                minDistance = dist;
                closestPointOnBone = pointOnBone;
            }
        }

        distance = minDistance;
        return closestPointOnBone;
    }

    protected IEnumerator CheckElapsedTimeRoutine()
    {
        yield return new WaitForSeconds(maxTime);
        if (graspState == GraspState.Grasping)
        {
            graspState = GraspState.Failed;
            Debug.LogWarning("Grasp timed out.");
            StopAllCoroutines();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!debugMode || handCollisionManager == null || currentTargetObject == null)
            return;

        Gizmos.color = Color.blue;
        float minDistance;

        if (showBoneGizmos)
        {
            foreach (var bone in handCollisionManager.handCollisionData)
            {
                Vector3 closestPointOnTarget = currentTargetObject.position; // fallback
                Vector3 closestPointOnFinger = bone.boneTransform.position; // fallback

                minDistance = float.MaxValue;
                foreach (var col in currentTargetColliders)
                {
                    UtilsFunctions.GetClosestPointsBetweenColliders(
                        bone.boneCollider,
                        col,
                        out Vector3 pointOnFinger,
                        out Vector3 pointOnCol
                    );

                    float dist = Vector3.Distance(pointOnFinger, pointOnCol);
                    if (dist < minDistance && dist > 0f)
                    {
                        minDistance = dist;
                        closestPointOnTarget = pointOnCol;
                        closestPointOnFinger = pointOnFinger;
                    }
                }
                Gizmos.DrawLine(closestPointOnFinger, closestPointOnTarget);
            }
        }

        Gizmos.color = Color.blue;
        Vector3 palmPosition = hand.palm.transform.position;
        Vector3 closestTargetPosition = GetClosestPointOnTarget(palmPosition);
        Gizmos.DrawLine(palmPosition, closestTargetPosition);
    }
}

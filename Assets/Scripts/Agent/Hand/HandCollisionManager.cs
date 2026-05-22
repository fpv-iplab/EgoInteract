using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Hand))]
public class HandCollisionManager : MonoBehaviour
{
    [System.Serializable]
    public struct HandCollisionData
    {
        public Transform boneTransform;
        public Transform originalBoneTransform;
        public Collider boneCollider;
        public bool isColliding;
        public bool isPalm;
        public FingerType fingerType;
    }

    [HideInInspector]
    public Hand hand;

    public HandCollisionData[] handCollisionData;

    public bool debugMode = false;

    public void Init()
    {
        Collider[] colliders = gameObject.transform.GetComponentsInChildren<Collider>(true);
        handCollisionData = new HandCollisionData[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            handCollisionData[i].boneCollider = colliders[i];
            handCollisionData[i].boneTransform = colliders[i].transform;
            handCollisionData[i].originalBoneTransform = colliders[i].transform.parent;
            handCollisionData[i].isColliding = false;
            handCollisionData[i].isPalm = colliders[i].gameObject.name.ToLower().Contains("palm");
            handCollisionData[i].fingerType = hand.GetFingerTypeByName(
                colliders[i].gameObject.name
            );

            colliders[i].isTrigger = true;
            if (colliders[i].GetComponent<HandCollider>() == null)
                colliders[i].gameObject.AddComponent<HandCollider>();
        }
    }

    public bool IsAnyFingerColliding()
    {
        foreach (var bone in handCollisionData)
        {
            if (bone.isColliding)
                return true;
        }
        return false;
    }

    public bool IsFingerColliding(FingerType fingerType)
    {
        foreach (var bone in handCollisionData)
        {
            if (bone.boneTransform != null && bone.fingerType == fingerType)
            {
                if (bone.isColliding)
                    return true;
            }
        }
        return false;
    }

    public bool IsBoneFingerColliding(Transform bone)
    {
        foreach (var handBone in handCollisionData)
        {
            if (handBone.originalBoneTransform == bone)
            {
                return handBone.isColliding;
            }
        }
        return false;
    }

    public void SetColliding(Transform fingerTransform, bool isColliding)
    {
        for (int i = 0; i < handCollisionData.Length; i++)
        {
            if (handCollisionData[i].boneTransform == fingerTransform)
            {
                handCollisionData[i].isColliding = isColliding;
                return;
            }
        }
        Debug.LogWarning("Finger not found in HandCollisionManager.");
    }

    public Collider GetColliderByBone(Transform bone)
    {
        foreach (var handBone in handCollisionData)
        {
            if (handBone.originalBoneTransform == bone)
            {
                return handBone.boneCollider;
            }
        }
        return null;
    }

    public bool CheckCollisionBetweenBonesInEditor(Transform boneA, Transform boneB)
    {
        Collider colliderA = GetColliderByBone(boneA);
        Collider colliderB = GetColliderByBone(boneB);

        if (colliderA == null || colliderB == null)
        {
            Debug.LogWarning("One or both bones do not have associated colliders.");
            return false;
        }

        bool overlapped = Physics.ComputePenetration(
            colliderA,
            colliderA.transform.position,
            colliderA.transform.rotation,
            colliderB,
            colliderB.transform.position,
            colliderB.transform.rotation,
            out _,
            out _
        );

        return overlapped;
    }

    public bool CheckCollisionBetweenFingersInEditor(
        FingerType fingerTypeA,
        FingerType fingerTypeB,
        int startFromIndex = -1
    )
    {
        List<Collider> collidersA = new List<Collider>();
        List<Collider> collidersB = new List<Collider>();

        foreach (var handBone in handCollisionData)
        {
            if (handBone.fingerType == fingerTypeA)
            {
                int index = hand.GetFingerByType(fingerTypeA)
                    .GetBoneIndex(handBone.originalBoneTransform);
                if (startFromIndex >= 0 && index < startFromIndex)
                    continue;
                collidersA.Add(handBone.boneCollider);
            }
            else if (handBone.fingerType == fingerTypeB)
            {
                int index = hand.GetFingerByType(fingerTypeB)
                    .GetBoneIndex(handBone.originalBoneTransform);
                if (startFromIndex >= 0 && index < startFromIndex)
                    continue;
                collidersB.Add(handBone.boneCollider);
            }
        }

        bool overlapped = false;
        foreach (var colliderA in collidersA)
        {
            foreach (var colliderB in collidersB)
            {
                overlapped = Physics.ComputePenetration(
                    colliderA,
                    colliderA.transform.position,
                    colliderA.transform.rotation,
                    colliderB,
                    colliderB.transform.position,
                    colliderB.transform.rotation,
                    out _,
                    out _
                );

                if (overlapped)
                    break;
            }
            if (overlapped)
                break;
        }

        return overlapped;
    }

    public bool CheckCollinsionBetweenFingerAndPalmInEditor(
        FingerType fingerType,
        int startFromIndex = 2
    )
    {
        List<Collider> fingerColliders = new List<Collider>();
        Collider palmCollider = null;

        foreach (var handBone in handCollisionData)
        {
            if (handBone.fingerType == fingerType)
            {
                int index = hand.GetFingerByType(fingerType)
                    .GetBoneIndex(handBone.originalBoneTransform);
                if (startFromIndex >= 0 && index < startFromIndex)
                    continue;
                fingerColliders.Add(handBone.boneCollider);
            }
            else if (handBone.isPalm)
            {
                palmCollider = handBone.boneCollider;
            }
        }

        if (palmCollider == null)
        {
            Debug.LogWarning("Palm collider not found.");
            return false;
        }

        bool overlapped = false;
        foreach (var fingerCollider in fingerColliders)
        {
            overlapped = Physics.ComputePenetration(
                fingerCollider,
                fingerCollider.transform.position,
                fingerCollider.transform.rotation,
                palmCollider,
                palmCollider.transform.position,
                palmCollider.transform.rotation,
                out _,
                out _
            );

            if (overlapped)
                break;
        }

        return overlapped;
    }

    private void OnDrawGizmosSelected()
    {
        if (!debugMode)
            return;

        Gizmos.color = Color.green;
        foreach (var bone in handCollisionData)
        {
            if (bone.boneTransform != null)
            {
                Gizmos.color = bone.isColliding ? Color.red : Color.green;

                if (bone.isPalm)
                {
                    BoxCollider collider = bone.boneCollider as BoxCollider;
                    if (collider == null)
                        continue;
                    Gizmos.matrix = bone.boneCollider.transform.localToWorldMatrix;
                    Gizmos.DrawWireCube(collider.center, collider.size);
                }
                else
                {
                    CapsuleCollider collider = bone.boneCollider as CapsuleCollider;
                    if (collider == null)
                        continue;

                    Gizmos.matrix = bone.boneCollider.transform.localToWorldMatrix;

                    Vector3 offset = Vector3.zero;
                    offset[collider.direction] = collider.height * 0.5f - collider.radius;
                    UtilsFunctions.DrawWireCapsule(
                        collider.center + offset,
                        collider.center - offset,
                        collider.radius
                    );
                }
            }
        }
    }
}

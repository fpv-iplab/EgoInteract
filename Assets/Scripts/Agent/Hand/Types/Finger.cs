using UnityEngine;

[System.Serializable]
public class Finger
{
    public FingerType fingerType;
    public Transform[] bones;

    [SerializeField]
    public float[] blendWeights;

    public Transform tip;

    public Quaternion[] openRot;

    public BoneRotationControl[] boneRotationControl;

    public void RecordOpenPose()
    {
        if (bones == null || bones.Length == 0)
            return;

        openRot = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            openRot[i] = bones[i].localRotation;

        SyncBoneControls();
    }

    public void SetBlendWeight(float weight, int boneIndex = -1)
    {
        if (blendWeights == null || blendWeights.Length != bones.Length)
        {
            Debug.LogWarning("Blend weights not initialized properly.");
            return;
        }

        weight = Mathf.Clamp01(weight);

        if (boneIndex >= 0)
        {
            blendWeights[boneIndex] = weight;
        }
        else
        {
            for (int i = 0; i < bones.Length; i++)
            {
                blendWeights[i] = weight;
            }
        }
    }

    public float GetBlendWeight(int boneIndex = 0)
    {
        if (blendWeights == null || blendWeights.Length != bones.Length)
            return 0f;

        if (boneIndex >= 0 && boneIndex < blendWeights.Length)
        {
            return blendWeights[boneIndex];
        }

        if (boneIndex == -1)
        {
            return blendWeights[0];
        }
        return 0f;
    }

    public float GetBlendFromBone(Transform bone)
    {
        int index = GetBoneIndex(bone);
        if (index >= 0)
        {
            return blendWeights[index];
        }
        return 0f;
    }

    public float GetSumBlendWeights()
    {
        if (blendWeights == null || blendWeights.Length != bones.Length)
            return 0f;

        float sum = 0f;
        for (int i = 0; i < blendWeights.Length; i++)
        {
            sum += blendWeights[i];
        }
        return sum;
    }

    // Chiama questo metodo per allineare i boneRotationControls al numero di bones
    public void SyncBoneControls()
    {
        // Aggiunge un boneRotationControl per ogni osso
        int idx = 0;
        if (boneRotationControl == null || boneRotationControl.Length != bones.Length)
        {
            boneRotationControl = new BoneRotationControl[bones.Length];
        }
        if (blendWeights == null || bones.Length != blendWeights.Length)
        {
            blendWeights = new float[bones.Length];
        }
        foreach (var bone in bones)
        {
            if (bone == null)
                continue;

            if (!bone.TryGetComponent<BoneRotationControl>(out var control))
            {
                control = bone.gameObject.AddComponent<BoneRotationControl>();
            }
            boneRotationControl[idx] = control;
            control.initialRotation = openRot[idx];

            if (bone != bones[bones.Length - 1])
            {
                control.nextBone = bones[System.Array.IndexOf(bones, bone) + 1];
                if (idx > 0)
                {
                    control.prevBone = bones[System.Array.IndexOf(bones, bone) - 1];
                }
                else
                {
                    control.prevBone = null;
                }
            }
            else if (tip != null)
            {
                control.nextBone = tip;
                control.prevBone = bones[System.Array.IndexOf(bones, bone) - 1];
            }
            else
            {
                control.nextBone = null;
                control.prevBone = bones[System.Array.IndexOf(bones, bone) - 1];
            }
            idx++;
        }
    }

    public bool IsBoneInFinger(Transform bone)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == bone)
            {
                return true;
            }
        }
        return false;
    }

    public int GetBoneIndex(Transform bone)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == bone)
            {
                return i;
            }
        }
        return -1;
    }
}

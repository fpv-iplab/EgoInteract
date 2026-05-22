using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class HandPoseData
{
    public List<FingerType> fingerTypes = new List<FingerType>();
    public List<string> boneNames = new List<string>();
    public List<Quaternion> localRotations = new List<Quaternion>();
}

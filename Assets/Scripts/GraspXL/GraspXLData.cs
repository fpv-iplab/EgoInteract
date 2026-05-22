using System;
using System.Collections.Generic;
using System.Globalization;
using Defective.JSON;
using Unity.VisualScripting;
using UnityEngine;

[Serializable]
public class GraspXLData
{
    [Serializable]
    public class HandPoseData
    {
        public List<float> fingersPoses;
    }

    [Serializable]
    public struct GraspXLDataStruct
    {
        public List<HandPoseData> fingersPoses;

        public List<Vector3> handTranslations;

        public List<Vector3> handRotations;

        public List<Vector3> objRotations;

        public List<Vector3> objTranslations;
    }

    [SerializeField]
    public GraspXLDataStruct data;

    public GraspXLData(JSONObject data_, string obj_name, string hand = "right_hand")
    {
        data.handTranslations = new List<Vector3>();
        data.handRotations = new List<Vector3>();
        data.objTranslations = new List<Vector3>();
        data.objRotations = new List<Vector3>();
        data.fingersPoses = new List<HandPoseData>();

        foreach (var hand_trans in data_[hand]["trans"])
        {
            data.handTranslations.Add(
                new Vector3(
                    -float.Parse(hand_trans[0].ToString(), CultureInfo.InvariantCulture),
                    float.Parse(hand_trans[1].ToString(), CultureInfo.InvariantCulture),
                    float.Parse(hand_trans[2].ToString(), CultureInfo.InvariantCulture)
                )
            );
        }

        foreach (var obj_trans in data_[obj_name]["trans"])
        {
            data.objTranslations.Add(
                new Vector3(
                    -float.Parse(obj_trans[0].ToString(), CultureInfo.InvariantCulture),
                    float.Parse(obj_trans[1].ToString(), CultureInfo.InvariantCulture),
                    float.Parse(obj_trans[2].ToString(), CultureInfo.InvariantCulture)
                )
            );
        }

        foreach (var hand_rot in data_[hand]["rot"])
        {
            data.handRotations.Add(
                new Vector3(
                    float.Parse(hand_rot[0].ToString(), CultureInfo.InvariantCulture),
                    -float.Parse(hand_rot[1].ToString(), CultureInfo.InvariantCulture),
                    -float.Parse(hand_rot[2].ToString(), CultureInfo.InvariantCulture)
                )
            );
        }

        foreach (var obj_rot in data_[obj_name]["rot"])
        {
            data.objRotations.Add(
                new Vector3(
                    float.Parse(obj_rot[0].ToString(), CultureInfo.InvariantCulture),
                    -float.Parse(obj_rot[1].ToString(), CultureInfo.InvariantCulture),
                    -float.Parse(obj_rot[2].ToString(), CultureInfo.InvariantCulture)
                )
            );
        }

        foreach (var framePose in data_[hand]["pose"])
        {
            var currentFingers = new HandPoseData { fingersPoses = new List<float>() };
            for (int i = 0; i < 45; i++)
            {
                currentFingers.fingersPoses.Add(
                    float.Parse(framePose[i].ToString(), CultureInfo.InvariantCulture)
                );
            }
            data.fingersPoses.Add(currentFingers);
        }
    }
}

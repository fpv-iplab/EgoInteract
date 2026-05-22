public static class RootMotionReferences
{
    public static readonly string[] references = new string[]
    {
        "root",
        "pelvis",
        "left_hip",
        "left_knee",
        "left_ankle",
        "right_hip",
        "right_knee",
        "right_ankle",
        "left_shoulder",
        "left_elbow",
        "left_wrist",
        "right_shoulder",
        "right_elbow",
        "right_wrist",
        "head",
    };

    public static readonly int spineNum = 3; // Number of spine bones excluding root and pelvis
    public static readonly string[] spineReferences = new string[] { "spine1", "spine2", "spine3" };

    public static readonly int eyeNum = 2; // Number of eye bones
    public static readonly string[] eyeReferences = new string[]
    {
        "left_eye_smplhf",
        "right_eye_smplhf",
    };

    public static readonly string rootNode = "spine1";
}

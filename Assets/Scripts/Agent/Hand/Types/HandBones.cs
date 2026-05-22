/// <summary>
/// Static class containing the names of the hand bones for both left and right hands.
/// This is useful for initializing and managing hand models in the application.
/// Note: Ensure to not change the names unless the hand model is updated accordingly.
/// Note2: The order of the bones in the arrays matters for consistent finger indexing.
/// </summary>
public static class HandBones
{
    public static readonly string[] HandLeftBoneNames = new string[]
    {
        "left_index1",
        "left_index2",
        "left_index3",
        "left_middle1",
        "left_middle2",
        "left_middle3",
        "left_pinky1",
        "left_pinky2",
        "left_pinky3",
        "left_ring1",
        "left_ring2",
        "left_ring3",
        "left_thumb1",
        "left_thumb2",
        "left_thumb3",
    };

    public static readonly string[] HandRightBoneNames = new string[]
    {
        "right_index1",
        "right_index2",
        "right_index3",
        "right_middle1",
        "right_middle2",
        "right_middle3",
        "right_pinky1",
        "right_pinky2",
        "right_pinky3",
        "right_ring1",
        "right_ring2",
        "right_ring3",
        "right_thumb1",
        "right_thumb2",
        "right_thumb3",
    };
}

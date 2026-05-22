using Defective.JSON;
using UnityEngine;

public class GraspXLAnnotations : MonoBehaviour
{
    [SerializeField]
    private TextAsset[] _annotations;
    public TextAsset[] Annotations
    {
        get => _annotations;
        set { _annotations = value; }
    }

    public GraspXLData GetDataAtIndex(int index)
    {
        if (index < 0 || index >= _annotations.Length)
        {
            Debug.LogError("Index out of bounds for annotations array.");
            return null;
        }

        var jsonObj = new JSONObject(_annotations[index].text);
        return new GraspXLData(jsonObj, gameObject.name);
    }

    private void OnValidate()
    {
        Annotations = _annotations;
    }
}

using UnityEngine;

public class CopyObjectTransformPlay : MonoBehaviour
{
    [SerializeField]
    public Transform sourceTransform;

    private void LateUpdate()
    {
        if (sourceTransform == null)
            return;

        transform.position = sourceTransform.position;

        transform.rotation = sourceTransform.rotation;

        transform.localScale = sourceTransform.localScale;
    }
}

using UnityEngine;

public class SphereVisualizer : MonoBehaviour
{
    public float radius = 0.005f;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(transform.position, radius);
        foreach (Transform child in transform)
            Gizmos.DrawLine(transform.position, child.position);
    }
}

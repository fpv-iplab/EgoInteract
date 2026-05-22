using UnityEngine;

[System.Serializable]
public class BoneRotationControl : MonoBehaviour
{
    [HideInInspector]
    public Vector3 rotationSlider;

    public Quaternion initialRotation; // rotazione iniziale dell’osso

    public Transform nextBone; // riferimento all’osso successivo
    public Transform prevBone; // riferimento all’osso precedente

    HandPoseRecorder handPoseRecorder;

    Vector3 _lastXaxis,
        _lastYaxis,
        _lastZaxis;

    private FingerType _fingerType = FingerType.None;
    private int _boneIndex;

    public void Rotate()
    {
        if (handPoseRecorder == null)
            handPoseRecorder = GetComponentInParent<HandPoseRecorder>();

        if (_fingerType == FingerType.None)
        {
            _fingerType = handPoseRecorder.hand.GetFingerTypeByBone(transform);
            _boneIndex = handPoseRecorder.hand.GetFingerByType(_fingerType).GetBoneIndex(transform);
        }

        if (nextBone == null)
        {
            Debug.LogWarning("Next bone not assigned.");
            return;
        }

        ResetRotation();

        // Calcola gli assi del sistema di riferimento locale
        Vector3 xAxis,
            yAxis,
            zAxis;

        xAxis = (nextBone.transform.position - transform.position).normalized;
        yAxis = prevBone == null ? handPoseRecorder.transform.up : prevBone.transform.up;
        zAxis = Vector3.Cross(yAxis, xAxis).normalized;
        yAxis = Vector3.Cross(zAxis, xAxis).normalized;

        // Thumb special case
        if (_fingerType == FingerType.Thumb && _boneIndex > 0)
        {
            yAxis = (yAxis + zAxis).normalized;
            zAxis = Vector3.Cross(xAxis, yAxis).normalized;

            // if is left invert y and z
            if (handPoseRecorder.hand.isLeftHand)
            {
                Vector3 temp = yAxis;
                yAxis = zAxis;
                zAxis = temp;
            }
        }

        _lastXaxis = xAxis;
        _lastYaxis = yAxis;
        _lastZaxis = zAxis;

        // Calcola le rotazioni per ogni asse
        float angleX = rotationSlider.x;
        float angleY = rotationSlider.y;
        float angleZ = rotationSlider.z;

        // Applica la rotazione partendo dalla rotazione iniziale
        transform.Rotate(yAxis, angleY, Space.World);
        transform.Rotate(xAxis, angleX, Space.World);
        transform.Rotate(zAxis, angleZ, Space.World);
    }

    public void ResetRotation()
    {
        transform.localRotation = initialRotation;
    }

    private void OnDrawGizmosSelected()
    {
        if (handPoseRecorder == null)
            handPoseRecorder = GetComponentInParent<HandPoseRecorder>();
        if (handPoseRecorder == null || !handPoseRecorder.debugMode)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position + _lastXaxis * 0.05f);
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + _lastYaxis * 0.05f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + _lastZaxis * 0.05f);
    }
}

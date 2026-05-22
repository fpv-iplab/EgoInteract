using System.Collections.Generic;
using UnityEngine;

public enum ObjectZone
{
    TableFront,
    SideLeft,
    SideRight,
    SideNearLeft,
    SideNearRight,
    Default,
}

public class HandPoser : MonoBehaviour
{
    /*
    public bool isRightHand = false;

    public GameObject wrist;

    [Header("Base Constraints (Default)")]
    Vector3 baseMinRotation = new Vector3(-80f, -90f, -15f); // Y: da -90° a -70° (30° range)
    Vector3 baseMaxRotation = new Vector3(30f, -70f, 20f);

    [Header("Constraint Modifiers Based on Object Position")]
    [SerializeField]
    private Vector3 currentMinRotation,
        currentMaxRotation;

    Vector3 anatomicalMinRotation = new Vector3(-70f, -15f, -70f);
    Vector3 anatomicalMaxRotation = new Vector3(40f, 25f, 70f);

    public ObjectZone objectZone;

    public bool drawGizmos = false;

    void Awake()
    {
        Init();
    }

    public void Init()
    {
        _transformFromName = new Dictionary<string, Transform>();
        Transform[] transforms = gameObject.transform.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in transforms)
        {
            // Skip joints that are not in the hand joint names
            if (
                !System.Array.Exists(_handLeftJointNames, name => name == t.name)
                && !System.Array.Exists(_handRightJointNames, name => name == t.name)
            )
            {
                if (t.name == "right_wrist")
                {
                    isRightHand = true;
                }
                if (t.name.Contains("wrist"))
                {
                    wrist = t.gameObject;
                }
                continue;
            }
            _transformFromName.Add(t.name, t);
        }

        if (hoiScenario == null)
        {
            hoiScenario = FindFirstObjectByType<HOIScenario>();
        }
    }

    public bool SetGraspXLHandPose(
        Transform _object,
        bool correctPose = false,
        Transform agent = null
    )
    {
        if (correctPose && agent == null)
        {
            Debug.LogError("Agent cannot be null when correctPose is true.");
            return false;
        }

        GraspXLAnnotations annotations = _object.GetComponent<GraspXLAnnotations>();
        if (annotations == null || annotations.Annotations.Length == 0)
        {
            Debug.LogError("GraspXLAnnotations is null or empty. Cannot set hand pose.");
            return false;
        }

        bool foundCorrectPose = false;
        ObjectBoundsInfo objectBoundsInfo = _object.GetComponent<ObjectBoundsInfo>();

        Transform handTarget = isRightHand
            ? hoiScenario.agentManager.rightHandTarget.transform
            : hoiScenario.agentManager.leftHandTarget.transform;

        for (int i = 0; i < annotations.Annotations.Length; i++)
        {
            GraspXLData data = annotations.GetDataAtIndex(i);

            if (data == null)
            {
                Debug.LogError("GraspXLData is null. Cannot set hand pose.");
                return false;
            }

            int index = data.data.fingersPoses.Count - 1; // Use the last pose by default

            for (int attempt = 0; attempt < 40; attempt++)
            {
                transform.rotation = Quaternion.identity;
                Vector3 p1 = data.data.objTranslations[index];
                Quaternion r1 = Quaternion.AngleAxis(
                    data.data.objRotations[index].magnitude * Mathf.Rad2Deg,
                    data.data.objRotations[index].normalized
                );
                Vector3 p2 = data.data.handTranslations[index];
                Quaternion r2 = transform.rotation;
                Vector3 p3 = _object.position;
                Quaternion r3 = _object.rotation;

                wrist.transform.rotation = Quaternion.AngleAxis(
                    data.data.handRotations[index].magnitude * Mathf.Rad2Deg,
                    data.data.handRotations[index].normalized
                );

                var result = TransformUtils.CalculateRelativeTransform(p1, r1, p2, r2, p3, r3);
                transform.position = result.position;
                transform.rotation = result.rotation;

                SetHandPose(data.data.fingersPoses[index].fingersPoses);

                // NOTE: VERY BAD HACK
                if (correctPose)
                {
                    Quaternion handCorrectRotation =
                        Quaternion.Euler(0, -100f, 0) * agent.transform.rotation;

                    Transform _prevParentObject = _object.parent;
                    Transform _prevParentTransform = wrist.transform.parent;
                    _object.SetParent(wrist.transform);

                    wrist.transform.rotation = handCorrectRotation;
                    _object.parent = _prevParentObject;
                    wrist.transform.parent = _object;

                    ObjectSurfacePlacer.PlacedObject placedObject =
                        hoiScenario.objectSurfacePlacer.GetPlacedObjectById(
                            objectBoundsInfo.GetInstanceID()
                        );

                    objectBoundsInfo.SetPositionAtBase(placedObject.position);

                    wrist.transform.parent = _prevParentTransform;

                    foundCorrectPose = true;
                    break;
                }
                else
                {
                    objectZone = DetermineObjectZone(
                        _object.position,
                        isRightHand
                            ? hoiScenario.agentManager._prevRightShoulderPosition
                            : hoiScenario.agentManager._prevLeftShoulderPosition
                    );

                    // Set constraints based on the object zone
                    SetConstraintsForObjectZone(objectZone);

                    // check if the wrist rotation is within the constraints for the found correct pose
                    if (IsWristInValidRange(wrist.transform))
                    {
                        handTarget.position = wrist.transform.position;
                        handTarget.rotation = wrist.transform.rotation;
                        hoiScenario.agentManager.fullBodyBipedIK.solver.Update();
                        if (IsAnatomicalPose(hoiScenario.agentManager.rightHand.transform))
                        {
                            handTarget.position = isRightHand
                                ? hoiScenario.agentManager._prevRightHandTargetPosition
                                : hoiScenario.agentManager._prevLeftHandTargetPosition;
                            handTarget.rotation = isRightHand
                                ? hoiScenario.agentManager._prevRightHandTargetRotation
                                : hoiScenario.agentManager._prevLeftHandTargetRotation;
                            hoiScenario.agentManager.fullBodyBipedIK.solver.Update();
                            foundCorrectPose = true;
                            break;
                        }
                    }

                    hoiScenario.objectSurfacePlacer.RotateObjectInSamePosition(objectBoundsInfo);
                }
            }

            if (foundCorrectPose)
                break;
        }

        return foundCorrectPose;
    }

    public void SetLocalJointRotation(string name, Quaternion quatLocal)
    {
        Transform joint = _transformFromName[name];
        joint.localRotation = quatLocal;
    }

    public void SetHandPose(List<float> joints, bool startFromRelaxed = true)
    {
        for (int i = 0; i < 15; i++)
        {
            if (!isRightHand)
            {
                string name = _handLeftJointNames[i];
                float rodX =
                    joints[i * 3 + 0] + (startFromRelaxed ? _handRelaxedLeft[i * 3 + 0] : 0.0f);
                float rodY =
                    joints[i * 3 + 1] + (startFromRelaxed ? _handRelaxedLeft[i * 3 + 1] : 0.0f);
                float rodZ =
                    joints[i * 3 + 2] + (startFromRelaxed ? _handRelaxedLeft[i * 3 + 2] : 0.0f);
                Quaternion quat = TransformUtils.QuatFromRodrigues(rodX, rodY, rodZ);
                SetLocalJointRotation(name, quat);
            }
            else
            {
                string name = _handRightJointNames[i];
                float rodX =
                    joints[i * 3 + 0] + (startFromRelaxed ? _handRelaxedRight[i * 3 + 0] : 0.0f);
                float rodY =
                    joints[i * 3 + 1] + (startFromRelaxed ? _handRelaxedRight[i * 3 + 1] : 0.0f);
                float rodZ =
                    joints[i * 3 + 2] + (startFromRelaxed ? _handRelaxedRight[i * 3 + 2] : 0.0f);
                Quaternion quat = TransformUtils.QuatFromRodrigues(rodX, rodY, rodZ);
                SetLocalJointRotation(name, quat);
            }
        }
    }

    // Determina automaticamente la zona dell'oggetto
    public ObjectZone DetermineObjectZone(Vector3 objectPos, Vector3 handPos)
    {
        Vector3 relative = objectPos - handPos;

        // Poi posizione orizzontale
        if (Mathf.Abs(relative.x) > 0.3f)
        {
            return relative.x > 0 ? ObjectZone.SideRight : ObjectZone.SideLeft;
        }
        if (Mathf.Abs(relative.x) > 0.15f)
        {
            return relative.x > 0 ? ObjectZone.SideNearRight : ObjectZone.SideNearLeft;
        }

        // Default: davanti sul tavolo
        return ObjectZone.TableFront;
    }

    // Versione con zone predefinite
    private void SetConstraintsForObjectZone(ObjectZone zone)
    {
        switch (zone)
        {
            case ObjectZone.TableFront:
                currentMinRotation = new Vector3(-80f, -100f, -15f); // Y: da -90° a -70° (30° range)
                currentMaxRotation = new Vector3(30f, -80f, 20f);
                break;

            case ObjectZone.SideLeft:
                currentMinRotation = new Vector3(-80f, -140f, -20f); // Y: da -140° a -120° (20° range)
                currentMaxRotation = new Vector3(30f, -120f, 25f);
                break;

            case ObjectZone.SideRight:
                currentMinRotation = new Vector3(-80f, -60f, -20f); // Y: da -60° a -40° (20° range)
                currentMaxRotation = new Vector3(30f, -40f, 15f);
                break;

            case ObjectZone.SideNearLeft:
                currentMinRotation = new Vector3(-70f, -130f, -15f); // Y: da -110° a -95° (20 range)
                currentMaxRotation = new Vector3(25f, -110f, 15f);
                break;

            case ObjectZone.SideNearRight:
                currentMinRotation = new Vector3(-70f, -75f, -15f); // Y: da -75° a -60° (15° range)
                currentMaxRotation = new Vector3(25f, -60f, 15f);
                break;

            default:
                currentMinRotation = baseMinRotation;
                currentMaxRotation = baseMaxRotation;
                break;
        }
    }

    public bool IsAnatomicalPose(Transform wrist)
    {
        Vector3 wristRotationEuler = TransformUtils.NormalizeEulerAngles(
            wrist.transform.localEulerAngles
        );
        return IsWithinRange(wristRotationEuler, anatomicalMinRotation, anatomicalMaxRotation);
    }

    public bool IsWristInValidRange(Transform wrist)
    {
        Vector3 wristRotation = TransformUtils.NormalizeEulerAngles(wrist.transform.eulerAngles);
        return IsWithinRange(wristRotation, currentMinRotation, currentMaxRotation);
    }

    // Controlla se la rotazione è nel range
    private bool IsWithinRange(Vector3 rotation, Vector3 min, Vector3 max)
    {
        return rotation.x >= min.x
            && rotation.x <= max.x
            && rotation.y >= min.y
            && rotation.y <= max.y
            && rotation.z >= min.z
            && rotation.z <= max.z;
    }

    // draw gizmos for the hand joints
    private void OnDrawGizmosSelected()
    {
        if (!drawGizmos)
        {
            return;
        }

        if (_transformFromName == null)
        {
            Init();
        }

        // Disegna sfere per ogni joint
        foreach (var joint in _transformFromName)
        {
            if (joint.Value != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(joint.Value.position, 0.005f);
            }
        }

        if (wrist != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(wrist.transform.position, 0.005f);

            for (int i = 0; i < wrist.transform.childCount; i++)
            {
                Transform child = wrist.transform.GetChild(i);
                Gizmos.color = Color.blue;
                Gizmos.DrawLine(wrist.transform.position, child.position);
            }
        }

        // Disegna linee tra i giunti (esempio per l'indice)
        if (isRightHand)
        {
            for (int i = 0; i < _handRightJointNames.Length - 1; i++)
            {
                // disegna la linea solo se il nome del joint i e i+1 iniziano con lo stesso prefisso
                string jointName1 = _handRightJointNames[i].Split("_")[1];
                string jointName2 = _handRightJointNames[i + 1].Split("_")[1];

                if (jointName1[..^1] == jointName2[..^1])
                {
                    Transform joint1 = _transformFromName[_handRightJointNames[i]];
                    Transform joint2 = _transformFromName[_handRightJointNames[i + 1]];

                    if (joint1 != null && joint2 != null)
                    {
                        Gizmos.color = Color.blue;
                        Gizmos.DrawLine(joint1.position, joint2.position);
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < _handLeftJointNames.Length - 1; i++)
            {
                // disegna la linea solo se il nome del joint i e i+1 iniziano con lo stesso prefisso
                string jointName1 = _handLeftJointNames[i].Split("_")[1];
                string jointName2 = _handLeftJointNames[i + 1].Split("_")[1];

                if (jointName1[..^1] == jointName2[..^1])
                {
                    Transform joint1 = _transformFromName[_handLeftJointNames[i]];
                    Transform joint2 = _transformFromName[_handLeftJointNames[i + 1]];

                    if (joint1 != null && joint2 != null)
                    {
                        Gizmos.color = Color.blue;
                        Gizmos.DrawLine(joint1.position, joint2.position);
                    }
                }
            }
        }
    }

    string[] _handLeftJointNames = new string[]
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
    string[] _handRightJointNames = new string[]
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

    float[] _handFlatLeft = new float[]
    {
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
    };
    float[] _handFlatRight = new float[]
    {
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
        0.0f,
    };
    float[] _handRelaxedLeft = new float[]
    {
        0.11167871206998825f,
        0.042892176657915115f,
        -0.41644182801246643f,
        0.10881132632493973f,
        -0.06598567962646484f,
        -0.7562199831008911f,
        -0.09639296680688858f,
        -0.09091565757989883f,
        -0.18845929205417633f,
        -0.1180950403213501f,
        0.050943851470947266f,
        -0.529584527015686f,
        -0.14369840919971466f,
        0.055241700261831284f,
        -0.7048571109771729f,
        -0.01918291673064232f,
        -0.09233684837818146f,
        -0.33791351318359375f,
        -0.4570329785346985f,
        -0.1962839514017105f,
        -0.6254575252532959f,
        -0.21465237438678741f,
        -0.06599828600883484f,
        -0.5068942308425903f,
        -0.3697243630886078f,
        -0.060344625264406204f,
        -0.07949022948741913f,
        -0.1418696939945221f,
        -0.08585263043642044f,
        -0.6355282664299011f,
        -0.3033415973186493f,
        -0.05788097530603409f,
        -0.6313892006874084f,
        -0.17612089216709137f,
        -0.13209307193756104f,
        -0.37335458397865295f,
        0.8509643077850342f,
        0.27692273259162903f,
        -0.09154807031154633f,
        -0.4998394250869751f,
        0.02655647136271f,
        0.05288087576627731f,
        0.5355591773986816f,
        0.04596104100346565f,
        -0.2773580253124237f,
    };
    float[] _handRelaxedRight = new float[]
    {
        0.1117f,
        -0.0429f,
        0.4164f,
        0.1088f,
        0.0660f,
        0.7562f,
        -0.0964f,
        0.0909f,
        0.1885f,
        -0.1181f,
        -0.0509f,
        0.5296f,
        -0.1437f,
        -0.0552f,
        0.7049f,
        -0.0192f,
        0.0923f,
        0.3379f,
        -0.4570f,
        0.1963f,
        0.6255f,
        -0.2147f,
        0.0660f,
        0.5069f,
        -0.3697f,
        0.0603f,
        0.0795f,
        -0.1419f,
        0.0859f,
        0.6355f,
        -0.3033f,
        0.0579f,
        0.6314f,
        -0.1761f,
        0.1321f,
        0.3734f,
        0.8510f,
        -0.2769f,
        0.0915f,
        -0.4998f,
        -0.0266f,
        -0.0529f,
        0.5356f,
        -0.0460f,
        0.2774f,
    };
    public Dictionary<string, Transform> _transformFromName;

    HOIScenario hoiScenario;
    */
}

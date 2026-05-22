using System.Collections;
using UnityEngine;
using UnityEngine.Perception.Randomization.Samplers;
using UnityEngine.Perception.Randomization.Scenarios;

public class CustomCameraController : MonoBehaviour
{
    HOIScenario hoiScenario;

    Transform Head;
    public Vector3 positionOffset;
    public Vector3 rotationOffset;

    public float maxAngleDifference = 45f;

    public GameObject gazeTarget;

    [Range(0f, 1f)]
    public float rotationAlpha = 0.98f; // Complementary Filter alpha (0-1)

    private Quaternion filteredRotation;

    private UniformSampler uniformSampler;

    public float movementSpeed = 1.0f;
    public float movementAmount = 0.1f;

    private void Awake()
    {
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        if (hoiScenario == null)
        {
            Debug.LogError("HOIScenario not found in the active scenario.");
        }
        HOIScenario.OnIterationStartEvent += OnIterationStart;
        HOIScenario.OnIterationEndEvent += OnIterationEnd;

        Head = hoiScenario.agentManager.head.transform;

        if (Head != null)
        {
            // Initialize filtered rotation with initial head rotation + offset
            filteredRotation = Head.rotation * Quaternion.Euler(rotationOffset);
        }
        else
        {
            filteredRotation = transform.rotation;
        }
    }

    private void OnIterationStart()
    {
        StartCoroutine(AddRandomHeadMovement());
    }

    private void OnIterationEnd()
    {
        // Stop all coroutines related to gaze movement
        StopAllCoroutines();
        Vector3 forward = transform.forward;
        Vector3 gazePosition = transform.position + forward * 2f;
        gazePosition.y = hoiScenario.agentManager.head.transform.position.y - 0.2f;
        gazeTarget.transform.position = gazePosition;
    }

    void LateUpdate()
    {
        if (Head)
        {
            // Posizione diretta
            transform.position = Head.position;
            transform.Translate(positionOffset, Head);

            // Calcola la rotazione target con offset
            Quaternion targetRotation = Head.rotation * Quaternion.Euler(rotationOffset);

            // Complementary Filter per rotazione
            filteredRotation = Quaternion.Slerp(targetRotation, filteredRotation, rotationAlpha);

            float angleDifference = Quaternion.Angle(filteredRotation, targetRotation);

            if (angleDifference > maxAngleDifference)
            {
                // Forza la rotazione a rientrare nel limite massimo consentito
                filteredRotation = Quaternion.RotateTowards(
                    targetRotation,
                    filteredRotation,
                    maxAngleDifference
                );
            }

            transform.rotation = filteredRotation;
        }
    }

    /// <summary>
    /// Sets the gaze target to the specified position immediately.
    /// </summary>
    /// <param name="position"></param>
    public void SetGazeTargetPosition(Vector3 position) => gazeTarget.transform.position = position;

    /// <summary>
    /// Moves the gaze target to the specified position over the given duration.
    /// </summary>
    /// <param name="end"></param>
    /// <param name="duration"></param>
    public void MoveGaze(Vector3 end, float duration) =>
        StartCoroutine(MoveGazeCouroutine(end, duration));

    /// <summary>
    /// Coroutine to move the gaze target smoothly.
    /// </summary>
    /// <param name="end"></param>
    /// <param name="duration"></param>
    /// <returns></returns>
    private IEnumerator MoveGazeCouroutine(Vector3 end, float duration, bool addNoise = true)
    {
        Vector3 start = gazeTarget.transform.position;

        if (addNoise)
        {
            uniformSampler = new UniformSampler(-0.4f, 0.4f);
            end += new Vector3(
                uniformSampler.Sample(),
                uniformSampler.Sample(),
                uniformSampler.Sample()
            );
            uniformSampler = new UniformSampler(0.8f, 1.2f);
            duration *= uniformSampler.Sample();
        }

        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 currentGazePosition = Vector3.Lerp(start, end, smoothT);

            SetGazeTargetPosition(currentGazePosition);

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        SetGazeTargetPosition(end);
    }

    /// <summary>
    /// Relaxes the gaze target to a default forward position.
    /// </summary>
    public void RelaxGazeTarget()
    {
        if (gazeTarget != null)
        {
            Vector3 forward = transform.forward;
            Vector3 gazePosition = transform.position + forward * 2f;
            gazePosition.y = hoiScenario.agentManager.head.transform.position.y - 0.2f;
            MoveGaze(gazePosition, 1f);
        }
    }

    private IEnumerator AddRandomHeadMovement()
    {
        // Seeds casuali
        uniformSampler = new UniformSampler(0f, 100f);
        float seedX = uniformSampler.Sample();
        float seedY = uniformSampler.Sample();
        float seedZ = uniformSampler.Sample();

        Vector3 initialPosition = gazeTarget.transform.position;

        while (true)
        {
            // 1. Calcola il noise
            float noiseX = (Mathf.PerlinNoise(Time.time * movementSpeed + seedX, 0) - 0.5f) * 2;
            float noiseY = (Mathf.PerlinNoise(Time.time * movementSpeed + seedY, 0) - 0.5f) * 2;
            float noiseZ = (Mathf.PerlinNoise(Time.time * movementSpeed + seedZ, 0) - 0.5f) * 2;

            Vector3 noiseOffset = new Vector3(noiseX, noiseY, noiseZ) * movementAmount;
            gazeTarget.transform.position = noiseOffset + initialPosition;

            yield return new WaitForFixedUpdate();

            initialPosition = gazeTarget.transform.position - noiseOffset;
        }
    }

    [ContextMenu("Set Camera Position In Editor")]
    public void SetCameraPositionInEditor()
    {
        AgentManager agentManager = FindAnyObjectByType<AgentManager>();
        if (agentManager == null)
            return;

        Head = agentManager.head.transform;
        transform.position = Head.position;
        transform.Translate(positionOffset, Head);
        transform.localRotation = Quaternion.Euler(rotationOffset);
    }
}

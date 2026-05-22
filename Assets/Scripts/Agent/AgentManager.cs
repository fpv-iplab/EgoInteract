using System.Collections;
using System.Linq;
using MxM;
using MxMGameplay;
using RootMotion.FinalIK;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.GroundTruth.LabelManagement;
using UnityEngine.Perception.Randomization.Scenarios;

[RequireComponent(typeof(SMPLX))]
[RequireComponent(typeof(FullBodyBipedIK))]
[RequireComponent(typeof(LookAtIK))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(MxMAnimator))]
[RequireComponent(typeof(MxMTrajectoryGenerator))]
[RequireComponent(typeof(MxMRootMotionApplicator))]
[RequireComponent(typeof(UnityControllerWrapper))]
public class AgentManager : MonoBehaviour
{
    public IdLabelConfig idLabelConfig;

    public bool fullArm = true;

    public bool debugMode = false;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public SMPLX sMPLX;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public FullBodyBipedIK fullBodyBipedIK;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public LookAtIK lookAtIK;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public NavMeshAgent navMeshAgent;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Animator animator;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public MxMAnimator mxmAnimator;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public MxMTrajectoryGenerator mxmTrajectoryGenerator;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    MxMRootMotionApplicator mxmRootMotionApplicator;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public UnityControllerWrapper unityControllerWrapper;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GraspTrajectoryGeneratorBase graspTrajectoryGenerator;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GraspTrajectoryExecutorBase graspTrajectoryExecutor;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GameObject rightHandTarget,
        leftHandTarget,
        leftShoulder,
        rightShoulder,
        leftElbow,
        rightElbow,
        leftHand,
        rightHand,
        leftHandGraspTransform,
        rightHandGraspTransform,
        head;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Hand handManagerLeft,
        handManagerRight;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public GameObject handGraspSystemContainer;

    public CustomCameraController customCameraController;

    public Transform[] leftJoints,
        rightJoints;

    public GameObject rightHandPerceptionMesh,
        leftHandPerceptionMesh,
        containerPerceptionHand;

    public GameObject gazeTarget
    {
        get { return customCameraController.gazeTarget; }
        set { customCameraController.gazeTarget = value; }
    }

    public float rightArmLength
    {
        get
        {
            if (rightShoulder == null || rightElbow == null || rightHand == null)
                return 0f;
            return Vector3.Distance(rightShoulder.transform.position, rightElbow.transform.position)
                + Vector3.Distance(rightElbow.transform.position, rightHand.transform.position);
        }
    }

    public float leftArmLength
    {
        get
        {
            if (leftShoulder == null || leftElbow == null || leftHand == null)
                return 0f;
            return Vector3.Distance(leftShoulder.transform.position, leftElbow.transform.position)
                + Vector3.Distance(leftElbow.transform.position, leftHand.transform.position);
        }
    }

    private bool _isInitialized = false;

    private HOIScenario hoiScenario;

    /// <summary>
    /// Initialize the Agent Manager
    /// </summary>
    public void Init()
    {
        _isInitialized = true;

        // Get some required components
        sMPLX = GetComponent<SMPLX>();
        lookAtIK = GetComponent<LookAtIK>();
        fullBodyBipedIK = GetComponent<FullBodyBipedIK>();
        navMeshAgent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        mxmAnimator = GetComponent<MxMAnimator>();
        mxmTrajectoryGenerator = GetComponent<MxMTrajectoryGenerator>();
        mxmRootMotionApplicator = GetComponent<MxMRootMotionApplicator>();
        unityControllerWrapper = GetComponent<UnityControllerWrapper>();
        graspTrajectoryGenerator = GetComponent<GraspTrajectoryGeneratorBase>();
        graspTrajectoryExecutor = GetComponent<GraspTrajectoryExecutorBase>();
        customCameraController = FindAnyObjectByType<CustomCameraController>();

        // Creates targets if they don't exist
        if (gazeTarget == null || rightHandTarget == null || leftHandTarget == null)
        {
            // Delete existing utils object if any
            Transform existingUtils = transform.Find("Utils");
            if (existingUtils != null)
                DestroyImmediate(existingUtils.gameObject);
            GameObject utils = new GameObject("Utils");
            utils.transform.parent = transform;

            gazeTarget = new GameObject("GazeTarget");
            gazeTarget.transform.parent = utils.transform;

            gazeTarget.transform.localPosition = new Vector3(0f, 0.2f, 2f);
            rightHandTarget = new GameObject("RightHandTarget");
            rightHandTarget.transform.parent = utils.transform;
            leftHandTarget = new GameObject("LeftHandTarget");
            leftHandTarget.transform.parent = utils.transform;
        }

        // Initialize targets and references
        SetupRootMotionReferences();

        sMPLX.Reset();
        sMPLX.SetBodyPose(SMPLX.BodyPose.C);

        rightShoulder = fullBodyBipedIK.references.rightUpperArm.gameObject;
        leftShoulder = fullBodyBipedIK.references.leftUpperArm.gameObject;

        rightElbow = fullBodyBipedIK.references.rightForearm.gameObject;
        leftElbow = fullBodyBipedIK.references.leftForearm.gameObject;

        rightHand = fullBodyBipedIK.references.rightHand.gameObject;
        leftHand = fullBodyBipedIK.references.leftHand.gameObject;

        head = fullBodyBipedIK.references.head.gameObject;

        // Take childen of rightHand and leftHand as fingers + tip
        rightJoints = new Transform[HandBones.HandRightBoneNames.Length + 5];
        for (int i = 0; i < HandBones.HandRightBoneNames.Length; i++)
        {
            rightJoints[i] = UtilsFunctions.FindDeepChild(
                rightHand.transform,
                HandBones.HandRightBoneNames[i]
            );
        }

        // Per ogni dito prendi l'ultima articolazione e crea un nuovo GameObject come figlio chiamato "tip" (es. index_3 -> index_tip) e salvalo nell'array rightJoints
        for (int i = 0; i < 5; i++)
        {
            // prendi il nome di
            int fingerIndex = (3 * (i + 1)) - 1;
            // sostituisci l'ultima cifra con 4 per ottenere il nome del tip
            string tipBoneNameRight =
                HandBones
                    .HandRightBoneNames[fingerIndex]
                    .Substring(0, HandBones.HandRightBoneNames[fingerIndex].Length - 1) + "_tip";
            // crea il tip se non esiste già (per evitare di crearli più volte in edit mode)
            if (rightJoints[fingerIndex].Find(tipBoneNameRight) != null)
            {
                rightJoints[HandBones.HandRightBoneNames.Length + i] = rightJoints[fingerIndex]
                    .Find(tipBoneNameRight);
                continue;
            }
            GameObject tip = new GameObject(tipBoneNameRight);
            tip.transform.parent = rightJoints[fingerIndex];
            rightJoints[HandBones.HandRightBoneNames.Length + i] = tip.transform;
        }

        leftJoints = new Transform[HandBones.HandLeftBoneNames.Length + 5];
        for (int i = 0; i < HandBones.HandLeftBoneNames.Length; i++)
        {
            leftJoints[i] = UtilsFunctions.FindDeepChild(
                leftHand.transform,
                HandBones.HandLeftBoneNames[i]
            );
        }

        // Create the 5 tip
        for (int i = 0; i < 5; i++)
        {
            // prendi il nome di
            int fingerIndex = (3 * (i + 1)) - 1;
            // sostituisci l'ultima cifra con 4 per ottenere il nome del tip
            string tipBoneNameLeft =
                HandBones
                    .HandLeftBoneNames[fingerIndex]
                    .Substring(0, HandBones.HandLeftBoneNames[fingerIndex].Length - 1) + "_tip";
            // crea il tip se non esiste già (per evitare di crearli più volte in edit mode)
            if (leftJoints[fingerIndex].Find(tipBoneNameLeft) != null)
            {
                leftJoints[HandBones.HandLeftBoneNames.Length + i] = leftJoints[fingerIndex]
                    .Find(tipBoneNameLeft);
                continue;
            }
            GameObject tip = new GameObject(tipBoneNameLeft);
            tip.transform.parent = leftJoints[fingerIndex];
            leftJoints[HandBones.HandLeftBoneNames.Length + i] = tip.transform;
        }

        // Create hand grasp transforms
        InitHandGraspSystem();

        // Aggiusta la posizione dei tip
        for (int i = 0; i < 5; i++)
        {
            foreach (FingerType fingerType in System.Enum.GetValues(typeof(FingerType)))
            {
                if (fingerType == FingerType.None)
                    continue;
                Transform sourceTip = handManagerRight.GetTipByFingerType(fingerType);
                Transform targetTip = UtilsFunctions.FindDeepChild(transform, sourceTip.name);
                if (targetTip != null && sourceTip != null)
                {
                    targetTip.position = sourceTip.position;
                    targetTip.rotation = sourceTip.rotation;
                    if (targetTip.GetComponent<JointLabel>() == null)
                        targetTip.AddComponent<JointLabel>().labels =
                            new System.Collections.Generic.List<string> { targetTip.name };
                }
                sourceTip = handManagerLeft.GetTipByFingerType(fingerType);
                targetTip = UtilsFunctions.FindDeepChild(transform, sourceTip.name);
                if (targetTip != null && sourceTip != null)
                {
                    targetTip.position = sourceTip.position;
                    targetTip.rotation = sourceTip.rotation;
                    if (targetTip.GetComponent<JointLabel>() == null)
                        targetTip.AddComponent<JointLabel>().labels =
                            new System.Collections.Generic.List<string> { targetTip.name };
                }
            }
        }

        // Set some MxM parameters
        mxmRootMotionApplicator.EnableGravity = true;

        // default GraspTrajectoryGenerator if none is assigned
        if (graspTrajectoryGenerator == null)
            graspTrajectoryGenerator = gameObject.AddComponent<GraspTrajectoryGeneratorBezier>();

        // default GraspTrajectoryExecutor if none is assigned
        if (graspTrajectoryExecutor == null)
            graspTrajectoryExecutor = gameObject.AddComponent<GraspTrajectoryExecutor>();
    }

    /// <summary>
    /// Initialize the hand grasp system
    /// </summary>
    public void InitHandGraspSystem()
    {
        // Create a parent object for the hand grasp system
        handGraspSystemContainer = GameObject.Find("HandGraspSystem");
        if (handGraspSystemContainer == null)
        {
            handGraspSystemContainer = new GameObject("HandGraspSystem");
        }
        else
        {
            DestroyImmediate(handGraspSystemContainer);
            handGraspSystemContainer = new GameObject("HandGraspSystem");
        }

        if (rightHandGraspTransform == null)
        {
            rightHandGraspTransform = Instantiate(
                rightHand,
                rightHand.transform.position,
                rightHand.transform.rotation
            );
            rightHandGraspTransform.name = "RightHandGraspTransform";
            handManagerRight = rightHandGraspTransform.AddComponent<Hand>();
            handManagerRight.agentManager = this;
            handManagerRight.isLeftHand = false;
            rightHandGraspTransform.transform.SetParent(handGraspSystemContainer.transform);
            rightHandGraspTransform.transform.position = rightHand.transform.position;
            rightHandGraspTransform.transform.rotation = rightHand.transform.rotation;
            rightHandGraspTransform.AddComponent<GraspControllerFinalIK>();
        }
        handManagerRight.Init();

        if (leftHandGraspTransform == null)
        {
            leftHandGraspTransform = Instantiate(
                leftHand,
                leftHand.transform.position,
                leftHand.transform.rotation
            );
            leftHandGraspTransform.name = "LeftHandGraspTransform";
            handManagerLeft = leftHandGraspTransform.AddComponent<Hand>();
            handManagerLeft.agentManager = this;
            handManagerLeft.isLeftHand = true;
            leftHandGraspTransform.transform.SetParent(handGraspSystemContainer.transform);
            leftHandGraspTransform.transform.position = leftHand.transform.position;
            leftHandGraspTransform.transform.rotation = leftHand.transform.rotation;
            leftHandGraspTransform.AddComponent<GraspControllerFinalIK>();
        }
        handManagerLeft.Init();

        // Check if agentCacheClone exists
        Transform agentClone = UtilsFunctions.FindDeepChild(
            handGraspSystemContainer.transform,
            "AgentCacheClone"
        );
        if (agentClone != null)
            DestroyImmediate(agentClone.gameObject);

        // FullBodyBipedIK cache clone
        agentClone = UtilsFunctions
            .CreateEmptyCopy(gameObject, "AgentCacheClone", handGraspSystemContainer.transform)
            .transform;
        FullBodyBipedIK fbbikClone = agentClone.gameObject.AddComponent<FullBodyBipedIK>();

        SetupRootMotionReferences(
            rootNode: agentClone,
            ik: fbbikClone,
            _rightHandTarget: UtilsFunctions.FindDeepChild(agentClone, rightHandTarget.name),
            _leftHandTarget: UtilsFunctions.FindDeepChild(agentClone, leftHandTarget.name),
            setupLookAt: false
        );
        fbbikClone.fixTransforms = false;
        agentClone.gameObject.AddComponent<RootMotionVisualizer>();

        InitPerceptionHand();
    }

    public void InitPerceptionHand()
    {
        // Create a parent object for the hand perception system
        containerPerceptionHand = GameObject.Find("PerceptionHandContainer");
        if (containerPerceptionHand == null)
            containerPerceptionHand = new GameObject("PerceptionHandContainer");
        else
        {
            DestroyImmediate(containerPerceptionHand);
            containerPerceptionHand = new GameObject("PerceptionHandContainer");
        }

        var entries = idLabelConfig.labelEntries.Select(entry => entry.label).ToArray();

        // Setup Mano Destra (es. usa la label all'indice 3)
        SetupHandPerception(
            true,
            handGraspSystemContainer.transform,
            containerPerceptionHand,
            entries[3],
            fullArm
        );

        // Setup Mano Sinistra (es. usa la label all'indice 4, o quella corretta per la sinistra)
        SetupHandPerception(
            false,
            handGraspSystemContainer.transform,
            containerPerceptionHand,
            entries[4],
            fullArm
        );

        SetupEmptyBody(handGraspSystemContainer.transform, containerPerceptionHand);
    }

    public void SetupHandPerception(
        bool isRight,
        Transform handGraspSystemContainer,
        GameObject containerPerceptionHand,
        string targetLabel,
        bool fullArm = true
    )
    {
        // 1. Definisco i nomi in base alla mano destra o sinistra
        string sidePrefix = isRight ? "right" : "left";
        string perceptionMeshName = $"{sidePrefix}HandPerceptionMesh";
        string wristName = sidePrefix + (fullArm ? "_shoulder" : "_wrist");
        ;

        // 2. Controllo se esiste già e lo distruggo
        Transform handPerception = UtilsFunctions.FindDeepChild(
            handGraspSystemContainer,
            perceptionMeshName
        );
        if (handPerception != null)
        {
            DestroyImmediate(handPerception.gameObject);
        }

        // 3. Creo la copia vuota
        handPerception = UtilsFunctions
            .CreateEmptyCopy(gameObject, perceptionMeshName, containerPerceptionHand.transform)
            .transform;
        handPerception.transform.position = gameObject.transform.position;

        // 4. Copio e rimappo gli SkinnedMeshRenderer
        SkinnedMeshRenderer[] skinnedMeshRenderers =
            gameObject.GetComponentsInChildren<SkinnedMeshRenderer>();

        foreach (SkinnedMeshRenderer smr in skinnedMeshRenderers)
        {
            var targetT = UtilsFunctions.FindDeepChild(handPerception, smr.gameObject.name);
            if (!targetT)
                continue;

            var targetSmr = targetT.GetComponent<SkinnedMeshRenderer>();
            if (!targetSmr)
                targetSmr = targetT.gameObject.AddComponent<SkinnedMeshRenderer>();

            targetSmr.sharedMesh = smr.sharedMesh;
            targetSmr.sharedMaterials = smr.sharedMaterials;

            // Root bone
            if (smr.rootBone != null)
            {
                targetSmr.rootBone = UtilsFunctions.FindDeepChild(
                    handPerception,
                    smr.rootBone.name
                );
            }

            // Rimappatura Bones
            var remappedBones = new Transform[smr.bones.Length];
            for (int i = 0; i < smr.bones.Length; i++)
            {
                if (smr.bones[i] != null)
                {
                    remappedBones[i] = UtilsFunctions.FindDeepChild(
                        handPerception,
                        smr.bones[i].name
                    );
                }
            }
            targetSmr.bones = remappedBones;

            // copy di blendshapes weights se presenti (es. per la mano potrebbe essere necessario)
            for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++)
            {
                float weight = smr.GetBlendShapeWeight(i);
                targetSmr.SetBlendShapeWeight(i, weight);
            }

            // Bounds
            targetSmr.localBounds = smr.localBounds;
            targetSmr.updateWhenOffscreen = true;

            // Aggiungo la label (usando il parametro targetLabel invece di entries[3] fisso)
            var labeling = targetSmr.gameObject.GetComponent<Labeling>();
            if (labeling == null)
                labeling = targetSmr.gameObject.AddComponent<Labeling>();

            labeling.labels = new System.Collections.Generic.List<string> { targetLabel };

            // copy the SMPLX component if the original object has it (es. per la mano potrebbe essere necessario)
            var originalSmplx = gameObject.GetComponent<SMPLX>();
            if (originalSmplx != null)
            {
                var targetSmplx = handPerception.gameObject.AddComponent<SMPLX>();
                targetSmplx.betas = originalSmplx.betas;
                targetSmplx.SnapToGroundPlane();
            }
        }

        // 5. Setup del polso e dei suoi figli (Spostato FUORI dal foreach per non duplicare i componenti!)

        var originalWrist = UtilsFunctions.FindDeepChild(transform, wristName);
        var targetWrist = UtilsFunctions.FindDeepChild(handPerception, wristName);

        if (originalWrist != null && targetWrist != null)
        {
            // NOTA: Qui stai ancora usando CopyObjectTransformPlay. Se preferisci, puoi usare il ParentConstraint di cui parlavamo prima!
            targetWrist.gameObject.AddComponent<CopyObjectTransformPlay>().sourceTransform =
                originalWrist.transform; // Puoi anche specificare un altro transform come sorgente se vuoi

            UtilsFunctions.AddCopyTransformRecursively(
                originalWrist.gameObject,
                targetWrist.gameObject,
                false
            );

            // Parent e allineamento gerarchia
            targetWrist.SetParent(handPerception.transform);

            // Assumo che "SMPLX-female" sia lo stesso per entrambe le mani, se cambia va parametrizzato anche questo
            var prevBones = UtilsFunctions.FindDeepChild(handPerception, "SMPLX-female");
            if (prevBones != null)
            {
                prevBones.SetParent(targetWrist);
                prevBones.transform.localPosition = Vector3.zero;
                prevBones.transform.localRotation = Quaternion.identity;
                prevBones.transform.localScale = Vector3.zero;
            }
        }

        // 6. Cambio il Layer per nascondere la perception hand
        UtilsFunctions.SetLayerRecursively(
            containerPerceptionHand,
            LayerMask.NameToLayer("HidePerception")
        );
    }

    public void SetupEmptyBody(
        Transform handGraspSystemContainer,
        GameObject containerPerceptionHand,
        bool fullArm = true
    )
    {
        // 1. Definisco i nomi in base alla mano destra o sinistra
        string perceptionMeshName = $"EmptyBodyPerceptionMesh";

        // 2. Controllo se esiste già e lo distruggo
        Transform bodyPerception = UtilsFunctions.FindDeepChild(
            handGraspSystemContainer,
            perceptionMeshName
        );
        if (bodyPerception != null)
        {
            DestroyImmediate(bodyPerception.gameObject);
        }

        // 3. Creo la copia vuota
        bodyPerception = UtilsFunctions
            .CreateEmptyCopy(gameObject, gameObject.name, containerPerceptionHand.transform)
            .transform;
        bodyPerception.transform.position = gameObject.transform.position;

        // 4. Copio e rimappo gli SkinnedMeshRenderer
        SkinnedMeshRenderer[] skinnedMeshRenderers =
            gameObject.GetComponentsInChildren<SkinnedMeshRenderer>();

        foreach (SkinnedMeshRenderer smr in skinnedMeshRenderers)
        {
            var targetT = UtilsFunctions.FindDeepChild(bodyPerception, smr.gameObject.name);
            if (!targetT)
                continue;

            var targetSmr = targetT.GetComponent<SkinnedMeshRenderer>();
            if (!targetSmr)
                targetSmr = targetT.gameObject.AddComponent<SkinnedMeshRenderer>();

            targetSmr.sharedMesh = smr.sharedMesh;
            targetSmr.sharedMaterials = smr.sharedMaterials;

            // Root bone
            if (smr.rootBone != null)
            {
                targetSmr.rootBone = UtilsFunctions.FindDeepChild(
                    bodyPerception,
                    smr.rootBone.name
                );
            }

            // Rimappatura Bones
            var remappedBones = new Transform[smr.bones.Length];
            for (int i = 0; i < smr.bones.Length; i++)
            {
                if (smr.bones[i] != null)
                {
                    remappedBones[i] = UtilsFunctions.FindDeepChild(
                        bodyPerception,
                        smr.bones[i].name
                    );
                }
            }
            targetSmr.bones = remappedBones;

            // copy di blendshapes weights se presenti (es. per la mano potrebbe essere necessario)
            for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++)
            {
                float weight = smr.GetBlendShapeWeight(i);
                targetSmr.SetBlendShapeWeight(i, weight);
            }

            // Bounds
            targetSmr.localBounds = smr.localBounds;
            targetSmr.updateWhenOffscreen = true;

            // copy the SMPLX component if the original object has it (es. per la mano potrebbe essere necessario)
            var originalSmplx = gameObject.GetComponent<SMPLX>();
            if (originalSmplx != null)
            {
                var targetSmplx = bodyPerception.gameObject.AddComponent<SMPLX>();
                targetSmplx.betas = originalSmplx.betas;
                targetSmplx.SnapToGroundPlane();
            }
        }

        // 5. Setup del polso e dei suoi figli (Spostato FUORI dal foreach per non duplicare i componenti!)
        var originalWrist = transform;
        var targetWrist = bodyPerception.transform;

        if (originalWrist != null && targetWrist != null)
        {
            // NOTA: Qui stai ancora usando CopyObjectTransformPlay. Se preferisci, puoi usare il ParentConstraint di cui parlavamo prima!
            targetWrist.gameObject.AddComponent<CopyObjectTransformPlay>().sourceTransform =
                originalWrist.transform; // Puoi anche specificare un altro transform come sorgente se vuoi

            UtilsFunctions.AddCopyTransformRecursively(
                originalWrist.gameObject,
                targetWrist.gameObject,
                false
            );
        }

        // 6. tolgo le braccia mettendo a zero la scala locale dei relativi bones (es. "right_shoulder")
        var rightShoulder = UtilsFunctions.FindDeepChild(
            bodyPerception,
            fullArm ? "right_shoulder" : "right_wrist"
        );
        if (rightShoulder != null)
        {
            rightShoulder.localScale = Vector3.zero;
            DestroyImmediate(rightShoulder.GetComponent<CopyObjectTransformPlay>());
        }
        var leftShoulder = UtilsFunctions.FindDeepChild(
            bodyPerception,
            fullArm ? "left_shoulder" : "left_wrist"
        );
        if (leftShoulder != null)
        {
            leftShoulder.localScale = Vector3.zero;
            DestroyImmediate(leftShoulder.GetComponent<CopyObjectTransformPlay>());
        }

        // 6. Cambio il Layer per nascondere la perception hand
        UtilsFunctions.SetLayerRecursively(
            containerPerceptionHand,
            LayerMask.NameToLayer("HidePerception")
        );
    }

    private void Awake()
    {
        hoiScenario = (HOIScenario)ScenarioBase.activeScenario;
        HOIScenario.OnIterationStartEvent += OnIterationStart;
        HOIScenario.OnIterationEndEvent += OnIterationEnd;
        if (!_isInitialized)
            Init();
    }

    private void OnIterationStart()
    {
        ToggleFBIKEffectorTargets(false);
    }

    private void OnIterationEnd()
    {
        StopAllCoroutines();
        ResetTargetTransformData();
    }

    private void FixedUpdate()
    {
        if (fullBodyBipedIK.solver.rightHandEffector.positionWeight == 0f)
        {
            rightHandTarget.transform.position = rightHand.transform.position;
            rightHandTarget.transform.rotation = rightHand.transform.rotation;
        }

        if (fullBodyBipedIK.solver.leftHandEffector.positionWeight == 0f)
        {
            leftHandTarget.transform.position = leftHand.transform.position;
            leftHandTarget.transform.rotation = leftHand.transform.rotation;
        }
        _lastLeftHandTargetPosition = leftHandTarget.transform.position;
        _lastLeftHandTargetRotation = leftHandTarget.transform.rotation;
        _lastRightHandTargetPosition = rightHandTarget.transform.position;
        _lastRightHandTargetRotation = rightHandTarget.transform.rotation;
    }

    private void SetupRootMotionReferences(
        Transform rootNode = null,
        FullBodyBipedIK ik = null,
        Transform _leftHandTarget = null,
        Transform _rightHandTarget = null,
        Transform _gazeTarget = null,
        bool setupLookAt = true
    )
    {
        if (rootNode == null)
            rootNode = transform;

        if (ik == null)
            ik = fullBodyBipedIK;

        if (_leftHandTarget == null)
            _leftHandTarget = leftHandTarget.transform;

        if (_rightHandTarget == null)
            _rightHandTarget = rightHandTarget.transform;

        if (_gazeTarget == null)
            _gazeTarget = gazeTarget.transform;

        RootMotion.BipedReferences bipedReferences = new RootMotion.BipedReferences();
        bipedReferences.root = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[0]
        );
        bipedReferences.pelvis = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[1]
        );
        bipedReferences.leftThigh = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[2]
        );
        bipedReferences.leftCalf = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[3]
        );
        bipedReferences.leftFoot = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[4]
        );
        bipedReferences.rightThigh = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[5]
        );
        bipedReferences.rightCalf = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[6]
        );
        bipedReferences.rightFoot = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[7]
        );
        bipedReferences.leftUpperArm = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[8]
        );
        bipedReferences.leftForearm = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[9]
        );
        bipedReferences.leftHand = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[10]
        );
        bipedReferences.rightUpperArm = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[11]
        );
        bipedReferences.rightForearm = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[12]
        );
        bipedReferences.rightHand = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[13]
        );
        bipedReferences.head = UtilsFunctions.FindDeepChild(
            rootNode,
            RootMotionReferences.references[14]
        );
        bipedReferences.spine = new Transform[RootMotionReferences.spineNum];
        for (int i = 0; i < RootMotionReferences.spineNum; i++)
        {
            bipedReferences.spine[i] = UtilsFunctions.FindDeepChild(
                rootNode,
                RootMotionReferences.spineReferences[i]
            );
        }
        bipedReferences.eyes = new Transform[RootMotionReferences.eyeNum];
        for (int i = 0; i < RootMotionReferences.eyeNum; i++)
        {
            bipedReferences.eyes[i] = UtilsFunctions.FindDeepChild(
                rootNode,
                RootMotionReferences.eyeReferences[i]
            );
        }
        ik.SetReferences(
            bipedReferences,
            UtilsFunctions.FindDeepChild(rootNode, RootMotionReferences.rootNode)
        );

        ik.solver.iterations = 10;
        ik.solver.headMapping.maintainRotationWeight = 0.8f;

        ik.solver.leftHandEffector.target = _leftHandTarget;
        ik.solver.rightHandEffector.target = _rightHandTarget;

        if (!setupLookAt)
            return;

        lookAtIK.solver.target = _gazeTarget;
        lookAtIK.solver.spine = new IKSolverLookAt.LookAtBone[RootMotionReferences.spineNum];
        for (int i = 0; i < RootMotionReferences.spineNum; i++)
        {
            lookAtIK.solver.spine[i] = new IKSolverLookAt.LookAtBone();
            lookAtIK.solver.spine[i].transform = bipedReferences.spine[i];
        }

        lookAtIK.solver.head = new IKSolverLookAt.LookAtBone();
        lookAtIK.solver.head.transform = bipedReferences.head;

        lookAtIK.solver.eyes = new IKSolverLookAt.LookAtBone[RootMotionReferences.eyeNum];
        for (int i = 0; i < RootMotionReferences.eyeNum; i++)
        {
            lookAtIK.solver.eyes[i] = new IKSolverLookAt.LookAtBone();
            lookAtIK.solver.eyes[i].transform = bipedReferences.eyes[i];
        }

        lookAtIK.solver.bodyWeight = 0.25f;
        lookAtIK.solver.headWeight = 0.5f;
    }

    /// <summary>
    /// Disable the MxM Animator component
    /// </summary>
    public void DisableMxMAnimator()
    {
        mxmAnimator.enabled = false;
        mxmAnimator.RootMotion = EMxMRootMotion.Off;
    }

    // Teleport the agent to a specific position and rotation
    public void TeleportAgent(Vector3 a_position, Quaternion a_rotation)
    {
        navMeshAgent.enabled = false;
        mxmAnimator.RootMotion = EMxMRootMotion.Off;
        unityControllerWrapper.SetPositionAndRotation(a_position, a_rotation);
        navMeshAgent.enabled = true;
        navMeshAgent.ResetPath();
    }

    // Navigate the agent to a specific position
    public void NavigateToTarget(Vector3 position)
    {
        mxmAnimator.RootMotion = EMxMRootMotion.RootMotionApplicator;
        navMeshAgent.isStopped = false;
        navMeshAgent.SetDestination(position);
    }

    public void AlignAgentToTarget(Vector3 targetPosition)
    {
        navMeshAgent.velocity = Vector3.zero;
        navMeshAgent.isStopped = true;
        navMeshAgent.ResetPath();

        StartCoroutine(SmoothRotateToTarget(targetPosition, 1f));
    }

    public void AlignDirectlyToTarget(Vector3 targetPosition)
    {
        Vector3 lookDirection = targetPosition - transform.position;
        lookDirection.y = 0;

        if (lookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = targetRotation;
        }
    }

    private IEnumerator SmoothRotateToTarget(Vector3 targetPosition, float duration)
    {
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);

            // Ricalcola la direzione e rotazione target ogni frame
            Vector3 direction = targetPosition - transform.position;
            float targetAngleY = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0, targetAngleY, 0);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
            yield return null;
        }

        // Ultima correzione per essere sicuri che la rotazione sia esatta
        Vector3 finalDirection = targetPosition - transform.position;
        float finalAngleY = Mathf.Atan2(finalDirection.x, finalDirection.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, finalAngleY, 0);
    }

    // Check if the agent is aligned with the target object
    public bool IsAgentAlignedWithTarget(Vector3 targetPosition, float threshold = 5f)
    {
        Vector3 directionVector = targetPosition - transform.position;

        float targetAngleY = Mathf.Atan2(directionVector.x, directionVector.z) * Mathf.Rad2Deg;
        float currentYAngle = transform.eulerAngles.y;

        // Calcola la differenza normalizzata tra -180 e 180
        float angleDifference = Mathf.DeltaAngle(currentYAngle, targetAngleY);

        // Restituisci true se la differenza angolare è piccola
        return Mathf.Abs(angleDifference) < threshold;
    }

    // Check if the agent has reached the destination
    public bool HasReachedDestination() =>
        navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance;

    /// <summary>
    /// Utility function to check if the agent can reach a specific point in the current NavMesh
    /// </summary>
    /// <param name="fromPoint"></param>
    /// <param name="toPoint"></param>
    /// <returns></returns>
    public bool CanAgentReachPoint(Vector3 fromPoint, Vector3 toPoint)
    {
        int areaMask = 1 << hoiScenario.surfaceDetector.navMeshSurfaceWalkable.defaultArea;
        NavMeshPath path = new NavMeshPath();
        bool exist = NavMesh.CalculatePath(fromPoint, toPoint, areaMask, path);
        return exist && path.status == NavMeshPathStatus.PathComplete;
    }

    // Reset the target transform data to the previous values
    public void ResetTargetTransformData()
    {
        sMPLX.SetHandPose(SMPLX.HandPose.Flat);
    }

    /// <summary>
    /// Align the hand targets to the current hand positions
    /// </summary>
    public void AlignHandTargetsToAgent()
    {
        // Set the hand targets to the current hand positions
        rightHandTarget.transform.position = _lastRightHandTargetPosition;
        rightHandTarget.transform.rotation = _lastRightHandTargetRotation;
        leftHandTarget.transform.position = _lastLeftHandTargetPosition;
        leftHandTarget.transform.rotation = _lastLeftHandTargetRotation;

        // store rest positions and rotations
        rightHandTargetRestPosition = rightHandTarget.transform.position;
        leftHandTargetRestPosition = leftHandTarget.transform.position;
        rightHandTargetRestRotation = rightHandTarget.transform.rotation;
        leftHandTargetRestRotation = leftHandTarget.transform.rotation;
    }

    // Toggle the FullBodyBipedIK effector targets
    public void ToggleFBIKEffectorTargets(bool active, bool rightHand = true, bool leftHand = true)
    {
        if (!active)
        {
            // Disable the FullBodyBipedIK effector targets
            if (leftHand)
            {
                fullBodyBipedIK.solver.leftHandEffector.target = null;
                fullBodyBipedIK.solver.leftHandEffector.positionWeight = 0f;
                fullBodyBipedIK.solver.leftHandEffector.rotationWeight = 0f;
            }
            if (rightHand)
            {
                fullBodyBipedIK.solver.rightHandEffector.target = null;
                fullBodyBipedIK.solver.rightHandEffector.positionWeight = 0f;
                fullBodyBipedIK.solver.rightHandEffector.rotationWeight = 0f;
            }
            return;
        }

        // Set the FullBodyBipedIK effector targets to the current hand targets
        if (rightHand)
        {
            fullBodyBipedIK.solver.rightHandEffector.target = rightHandTarget.transform;
            fullBodyBipedIK.solver.rightHandEffector.positionWeight = 1f;
            fullBodyBipedIK.solver.rightHandEffector.rotationWeight = 1f;
        }

        if (leftHand)
        {
            fullBodyBipedIK.solver.leftHandEffector.target = leftHandTarget.transform;
            fullBodyBipedIK.solver.leftHandEffector.positionWeight = 1f;
            fullBodyBipedIK.solver.leftHandEffector.rotationWeight = 1f;
        }
    }

    /// <summary>
    /// Utility function to move the gaze to a specific position over a duration
    /// </summary>
    /// <param name="end"></param>
    /// <param name="duration"></param>
    public void MoveGaze(Vector3 end, float duration) =>
        customCameraController.MoveGaze(end, duration);

    /// <summary>
    /// Utility function to relax the gaze target to a default position
    /// </summary>
    public void RelaxGazeTarget() => customCameraController.RelaxGazeTarget();

    /// <summary>
    /// Try to generate a grasp on the target object with the specified hand
    /// </summary>
    /// <param name="target"></param>
    /// <param name="isRightHand"></param>
    public void TryToGenerateGrasp(GameObject target, bool isRightHand = false)
    {
        if (isRightHand)
            handManagerRight.graspController.Grasp(target);
        else
            handManagerLeft.graspController.Grasp(target);
    }

    /// <summary>
    /// Utility function to check the current grasp state of the specified hand
    /// </summary>
    /// <param name="isRightHand"></param>
    /// <returns></returns>
    public GraspState CheckHandGraspState(bool isRightHand)
    {
        if (isRightHand)
            return handManagerRight.graspController.graspState;
        else
            return handManagerLeft.graspController.graspState;
    }

    public Transform[] GetJointTransforms(bool isRightHand)
    {
        if (isRightHand)
            return rightJoints;
        else
            return leftJoints;
    }

    public Transform GetHandGraspTransform(bool isRightHand)
    {
        if (isRightHand)
            return rightHandGraspTransform.transform;
        else
            return leftHandGraspTransform.transform;
    }

    public GameObject GetHandTarget(bool isRightHand)
    {
        if (isRightHand)
            return rightHandTarget;
        else
            return leftHandTarget;
    }

    /// <summary>
    /// Get the grasp controller of the specified hand
    /// </summary>
    /// <param name="isRightHand"></param>
    /// <returns></returns>
    public GraspControllerBase GetGraspController(bool isRightHand)
    {
        if (isRightHand)
            return handManagerRight.graspController;
        else
            return handManagerLeft.graspController;
    }

    public void TakeObject(Transform target, bool rightHand = true)
    {
        if (target == null)
        {
            Debug.LogWarning("Target object is null, cannot grab.");
            return;
        }

        _prevObjectTargetParent = target.parent;

        target.GetComponent<Rigidbody>().isKinematic = true;
        target.SetParent(rightHand ? rightHandTarget.transform : leftHandTarget.transform);
    }

    public void ReleaseObject(Transform target)
    {
        if (target == null)
        {
            return;
        }

        target.SetParent(_prevObjectTargetParent);
        target.GetComponent<Rigidbody>().isKinematic = false;
    }

    public void SetDebugMode(bool active)
    {
        debugMode = active;
        graspTrajectoryGenerator.debugMode = active;
        handManagerLeft.debugMode = active;
        handManagerRight.debugMode = active;
        handManagerLeft.graspController.debugMode = active;
        handManagerRight.graspController.debugMode = active;
        handManagerLeft.collisionManager.debugMode = active;
        handManagerRight.collisionManager.debugMode = active;
        handManagerLeft.poseRecorder.debugMode = active;
        handManagerRight.poseRecorder.debugMode = active;
    }

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Vector3 rightHandTargetRestPosition,
        leftHandTargetRestPosition;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Quaternion rightHandTargetRestRotation,
        leftHandTargetRestRotation;

    Transform _prevObjectTargetParent;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Vector3 _lastRightHandTargetPosition,
        _lastLeftHandTargetPosition;

    [ShowIf(ActionOnConditionFail.DONT_DRAW, ConditionOperator.AND, nameof(debugMode))]
    public Quaternion _lastRightHandTargetRotation,
        _lastLeftHandTargetRotation;
}

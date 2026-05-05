using UnityEngine;

public class ModelManipulation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandsProvider handsProvider;
    [SerializeField] private DichopticModelSetup modelSetup;
    [SerializeField] private DichopticOpacityController opacityController;

    [Header("Y Rotation - Right Wrist Twist")]
    [SerializeField] private float wristRotationSensitivity = 1.4f;
    [SerializeField] private float rotationLerpSpeed = 20f;
    [SerializeField] private float rotationActivationThreshold = 0.55f;

    [Header("X Rotation - Both Hands Move Up/Down")]
    [SerializeField] private float xMoveSensitivity = 600f;
    [SerializeField] private float xMovementThreshold = 0.0025f;
    [SerializeField] private float openPalmDistanceThreshold = 0.065f;

    [Header("Scaling")]
    [SerializeField] private float pinchThreshold = 0.7f;
    [SerializeField] private float scaleLerpSpeed = 20f;
    [SerializeField] private float minScaleMultiplier = 0.5f;
    [SerializeField] private float maxScaleMultiplier = 2.0f;

    [Header("Precision Mode")]
    [SerializeField] private float precisionPinchThreshold = 0.7f;
    [SerializeField] private float precisionMultiplier = 0.35f;
    [SerializeField] private float precisionToggleHoldDuration = 3f;

    private float precisionToggleTimer;
    private bool precisionToggleLatch;
    private bool precisionActiveCached;

    [Header("Reset")]
    [SerializeField] private float resetHoldDuration = 0.5f;
    [SerializeField] private float palmsFacingEachOtherDotThreshold = 0.6f;
    [SerializeField] private float maxResetHandHeightDifference = 0.08f;

    [Header("Dichoptic Toggle")]
    [SerializeField] private float toggleHoldDuration = 0.75f;

    private bool wasRotatingY;
    private bool wasScaling;
    private bool wasRotatingX;

    private Quaternion initialRightWristRotation;
    private float accumulatedYRotation;
    private float accumulatedXRotation;

    private float initialTwoHandDistance;
    private Vector3 initialModelAScale;
    private Vector3 initialModelBScale;

    private float previousLeftPalmY;
    private float previousRightPalmY;

    private Quaternion defaultRotationA = Quaternion.identity;
    private Quaternion defaultRotationB = Quaternion.identity;

    private float resetTimer;
    private float toggleTimer;
    private bool toggleLatch;

    private Vector3 previousLeftPalmTogglePosition;
    private bool hasPreviousLeftPalmTogglePosition;



    public bool IsPrecisionModeActive()
    {
        return precisionActiveCached;
    }

    private void Start()
    {
        if (modelSetup != null)
        {
            if (modelSetup.ModelATransform != null)
            {
                defaultRotationA = modelSetup.ModelATransform.rotation;
            }

            if (modelSetup.ModelBTransform != null)
            {
                defaultRotationB = modelSetup.ModelBTransform.rotation;
            }
        }
    }

    private void Update()
    {
        if (handsProvider == null || modelSetup == null)
        {
            return;
        }

        Transform modelA = modelSetup.ModelATransform;
        Transform modelB = modelSetup.ModelBTransform;

        if (modelA == null || modelB == null)
        {
            return;
        }

        HandlePrecisionModeToggle();
        bool precisionActive = precisionActiveCached;

        HandleDichopticToggle();
        HandleReset(modelA, modelB);
        HandleYRotation(precisionActive);
        HandleXRotation(precisionActive);
        HandleScaling(modelA, modelB, precisionActive);
        ApplyRotation(modelA, modelB);
    }

    private void HandlePrecisionModeToggle()
    {
        bool leftPinching = handsProvider.IsPinching(
            HandsProvider.HandType.Left,
            precisionPinchThreshold
        );

        bool rightPinching = handsProvider.IsPinching(
            HandsProvider.HandType.Right,
            pinchThreshold
        );

        bool canToggle = !rightPinching;

        if (canToggle && leftPinching)
        {
            precisionToggleTimer += Time.deltaTime;

            if (precisionToggleTimer >= precisionToggleHoldDuration && !precisionToggleLatch)
            {
                precisionActiveCached = !precisionActiveCached;
                precisionToggleLatch = true;
            }
        }
        else
        {
            precisionToggleTimer = 0f;
            precisionToggleLatch = false;
        }
    }

    private void HandleYRotation(bool precisionActive)
    {
        bool rightTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Right,
            HandsProvider.JointType.Wrist,
            out Pose wristPose
        );

        float rightPinchStrength = handsProvider.GetPinchStrength(HandsProvider.HandType.Right);
        bool rotationActive = rightTracked && rightPinchStrength >= rotationActivationThreshold;

        if (!rotationActive)
        {
            wasRotatingY = false;
            return;
        }

        if (!wasRotatingY)
        {
            initialRightWristRotation = wristPose.rotation;
            wasRotatingY = true;
            return;
        }

        Quaternion wristDelta = wristPose.rotation * Quaternion.Inverse(initialRightWristRotation);
        Vector3 wristEuler = wristDelta.eulerAngles;

        float sensitivity = precisionActive ? wristRotationSensitivity * precisionMultiplier : wristRotationSensitivity;
        float yawDelta = NormalizeAngle(wristEuler.y) * sensitivity;

        accumulatedYRotation += yawDelta;
        initialRightWristRotation = wristPose.rotation;
    }

    private void HandleXRotation(bool precisionActive)
    {
        bool leftTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Left,
            HandsProvider.JointType.Palm,
            out Pose leftPalmPose
        );

        bool rightTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Right,
            HandsProvider.JointType.Palm,
            out Pose rightPalmPose
        );

        if (!leftTracked || !rightTracked)
        {
            wasRotatingX = false;
            return;
        }

        bool leftOpen = IsOpenPalm(HandsProvider.HandType.Left);
        bool rightOpen = IsOpenPalm(HandsProvider.HandType.Right);

        if (!(leftOpen && rightOpen))
        {
            wasRotatingX = false;
            return;
        }

        float currentLeftY = leftPalmPose.position.y;
        float currentRightY = rightPalmPose.position.y;

        if (!wasRotatingX)
        {
            previousLeftPalmY = currentLeftY;
            previousRightPalmY = currentRightY;
            wasRotatingX = true;
            return;
        }

        float leftDelta = currentLeftY - previousLeftPalmY;
        float rightDelta = currentRightY - previousRightPalmY;

        previousLeftPalmY = currentLeftY;
        previousRightPalmY = currentRightY;

        bool bothMovingUp = leftDelta > xMovementThreshold && rightDelta > xMovementThreshold;
        bool bothMovingDown = leftDelta < -xMovementThreshold && rightDelta < -xMovementThreshold;

        float averageDelta = (leftDelta + rightDelta) * 0.5f;
        float sensitivity = precisionActive ? xMoveSensitivity * precisionMultiplier : xMoveSensitivity;

        if (bothMovingUp || bothMovingDown)
        {
            accumulatedXRotation -= averageDelta * sensitivity;
        }
    }

    private void HandleScaling(Transform modelA, Transform modelB, bool precisionActive)
    {
        bool leftPinching = handsProvider.IsPinching(HandsProvider.HandType.Left, pinchThreshold);
        bool rightPinching = handsProvider.IsPinching(HandsProvider.HandType.Right, pinchThreshold);

        bool hasLeftPinchPose = handsProvider.TryGetPinchPose(HandsProvider.HandType.Left, out Pose leftPinchPose);
        bool hasRightPinchPose = handsProvider.TryGetPinchPose(HandsProvider.HandType.Right, out Pose rightPinchPose);

        bool canScale = leftPinching && rightPinching && hasLeftPinchPose && hasRightPinchPose;

        if (!canScale)
        {
            wasScaling = false;
            return;
        }

        float currentDistance = Vector3.Distance(leftPinchPose.position, rightPinchPose.position);

        if (!wasScaling)
        {
            initialTwoHandDistance = currentDistance;
            initialModelAScale = modelA.localScale;
            initialModelBScale = modelB.localScale;
            wasScaling = true;
            return;
        }

        if (initialTwoHandDistance <= 0.0001f)
        {
            return;
        }

        float scaleMultiplier = currentDistance / initialTwoHandDistance;

        if (precisionActive)
        {
            scaleMultiplier = 1f + ((scaleMultiplier - 1f) * precisionMultiplier);
        }

        scaleMultiplier = Mathf.Clamp(scaleMultiplier, minScaleMultiplier, maxScaleMultiplier);

        Vector3 desiredScaleA = initialModelAScale * scaleMultiplier;
        Vector3 desiredScaleB = initialModelBScale * scaleMultiplier;

        modelA.localScale = Vector3.Lerp(modelA.localScale, desiredScaleA, Time.deltaTime * scaleLerpSpeed);
        modelB.localScale = Vector3.Lerp(modelB.localScale, desiredScaleB, Time.deltaTime * scaleLerpSpeed);
    }

    private void HandleReset(Transform modelA, Transform modelB)
    {
        bool leftTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Left,
            HandsProvider.JointType.Palm,
            out Pose leftPalmPose
        );

        bool rightTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Right,
            HandsProvider.JointType.Palm,
            out Pose rightPalmPose
        );

        if (!leftTracked || !rightTracked)
        {
            resetTimer = 0f;
            return;
        }

        bool leftOpen = IsOpenPalm(HandsProvider.HandType.Left);
        bool rightOpen = IsOpenPalm(HandsProvider.HandType.Right);

        Vector3 leftPalmRight = leftPalmPose.rotation * Vector3.right;
        Vector3 rightPalmLeft = -(rightPalmPose.rotation * Vector3.right);

        float facingDot = Vector3.Dot(leftPalmRight.normalized, rightPalmLeft.normalized);
        float heightDifference = Mathf.Abs(leftPalmPose.position.y - rightPalmPose.position.y);

        bool palmsFacingEachOther = facingDot > palmsFacingEachOtherDotThreshold;
        bool similarHeight = heightDifference < maxResetHandHeightDifference;

        if (leftOpen && rightOpen && palmsFacingEachOther && similarHeight)
        {
            resetTimer += Time.deltaTime;

            if (resetTimer >= resetHoldDuration)
            {
                accumulatedXRotation = 0f;
                accumulatedYRotation = 0f;

                modelA.rotation = defaultRotationA;
                modelB.rotation = defaultRotationB;

                resetTimer = 0f;
            }
        }
        else
        {
            resetTimer = 0f;
        }
    }

    private void HandleDichopticToggle()
    {
        bool leftTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Left,
            HandsProvider.JointType.Palm,
            out Pose leftPalmPose
        );

        bool rightTracked = handsProvider.TryGetJointPose(
            HandsProvider.HandType.Right,
            HandsProvider.JointType.Palm,
            out Pose rightPalmPose
        );

        bool leftOpen = leftTracked && IsOpenPalm(HandsProvider.HandType.Left);
        bool rightOpen = rightTracked && IsOpenPalm(HandsProvider.HandType.Right);

        bool rightPinching = handsProvider.IsPinching(HandsProvider.HandType.Right, pinchThreshold);
        bool leftPinching = handsProvider.IsPinching(HandsProvider.HandType.Left, pinchThreshold);

        if (!leftTracked)
        {
            toggleTimer = 0f;
            toggleLatch = false;
            hasPreviousLeftPalmTogglePosition = false;
            return;
        }

        if (!hasPreviousLeftPalmTogglePosition)
        {
            previousLeftPalmTogglePosition = leftPalmPose.position;
            hasPreviousLeftPalmTogglePosition = true;
        }

        float leftPalmMovement = Vector3.Distance(leftPalmPose.position, previousLeftPalmTogglePosition);
        previousLeftPalmTogglePosition = leftPalmPose.position;

        bool leftMostlyStill = leftPalmMovement < 0.003f;

        bool toggleGestureValid =
            leftOpen &&
            leftMostlyStill &&
            !rightOpen &&
            !rightPinching &&
            !leftPinching;

        if (toggleGestureValid)
        {
            toggleTimer += Time.deltaTime;

            if (toggleTimer >= toggleHoldDuration && !toggleLatch)
            {
                toggleLatch = true;

                if (opacityController != null)
                {
                    opacityController.ToggleDichopticMode();
                }
            }
        }
        else
        {
            toggleTimer = 0f;
            toggleLatch = false;
        }
    }

    private void ApplyRotation(Transform modelA, Transform modelB)
    {
        Quaternion targetRotationOffset = Quaternion.Euler(accumulatedXRotation, accumulatedYRotation, 0f);

        RotateModelInPlace(modelA, defaultRotationA * targetRotationOffset);
        RotateModelInPlace(modelB, defaultRotationB * targetRotationOffset);
    }

    private void RotateModelInPlace(Transform modelTransform, Quaternion desiredRotation)
    {
        Quaternion smoothedRotation = Quaternion.Slerp(
            modelTransform.rotation,
            desiredRotation,
            Time.deltaTime * rotationLerpSpeed
        );

        Vector3 center = GetRendererBoundsCenter(modelTransform);
        Quaternion deltaRotation = smoothedRotation * Quaternion.Inverse(modelTransform.rotation);
        deltaRotation.ToAngleAxis(out float angle, out Vector3 axis);

        if (float.IsNaN(axis.x) || axis.sqrMagnitude < 0.0001f || Mathf.Abs(angle) < 0.0001f)
        {
            modelTransform.rotation = smoothedRotation;
            return;
        }

        modelTransform.RotateAround(center, axis, angle);
        modelTransform.rotation = smoothedRotation;
    }

    private bool IsOpenPalm(HandsProvider.HandType handType)
    {
        bool hasPalm = handsProvider.TryGetJointPose(handType, HandsProvider.JointType.Palm, out Pose palmPose);
        bool hasIndexTip = handsProvider.TryGetJointPose(handType, HandsProvider.JointType.IndexTip, out Pose indexTipPose);
        bool hasLittleTip = handsProvider.TryGetJointPose(handType, HandsProvider.JointType.LittleTip, out Pose littleTipPose);
        bool hasThumbTip = handsProvider.TryGetJointPose(handType, HandsProvider.JointType.ThumbTip, out Pose thumbTipPose);

        if (!hasPalm || !hasIndexTip || !hasLittleTip || !hasThumbTip)
        {
            return false;
        }

        float indexDistance = Vector3.Distance(palmPose.position, indexTipPose.position);
        float littleDistance = Vector3.Distance(palmPose.position, littleTipPose.position);
        float thumbDistance = Vector3.Distance(palmPose.position, thumbTipPose.position);

        return indexDistance > openPalmDistanceThreshold &&
               littleDistance > openPalmDistanceThreshold * 0.9f &&
               thumbDistance > openPalmDistanceThreshold * 0.75f;
    }

    private Vector3 GetRendererBoundsCenter(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
        {
            return root.position;
        }

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        return combinedBounds.center;
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180f)
        {
            angle -= 360f;
        }

        while (angle < -180f)
        {
            angle += 360f;
        }

        return angle;
    }
}
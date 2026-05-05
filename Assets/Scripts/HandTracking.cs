using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Management;

public class handTracking : MonoBehaviour
{
    [Header("Joint visual settings")]
    [SerializeField] private float jointSize = 0.0125f;
    [SerializeField] private Material leftHandMaterial;
    [SerializeField] private Material rightHandMaterial;

    private XRHandSubsystem handSubsystem;

    private readonly Dictionary<XRHandJointID, Transform> leftJointVisuals = new();
    private readonly Dictionary<XRHandJointID, Transform> rightJointVisuals = new();

    private void Start()
    {
        handSubsystem = GetHandSubsystem();

        CreateHandVisuals(leftJointVisuals, "LeftHandVisuals", leftHandMaterial);
        CreateHandVisuals(rightJointVisuals, "RightHandVisuals", rightHandMaterial);
    }

    private void Update()
    {
        if (handSubsystem == null)
        {
            handSubsystem = GetHandSubsystem();
            if (handSubsystem == null)
                return;
        }

        UpdateHandVisuals(handSubsystem.leftHand, leftJointVisuals);
        UpdateHandVisuals(handSubsystem.rightHand, rightJointVisuals);
    }

    private XRHandSubsystem GetHandSubsystem()
    {
        if (XRGeneralSettings.Instance == null ||
            XRGeneralSettings.Instance.Manager == null ||
            XRGeneralSettings.Instance.Manager.activeLoader == null)
            return null;

        return XRGeneralSettings.Instance.Manager.activeLoader.GetLoadedSubsystem<XRHandSubsystem>();
    }

    private void CreateHandVisuals(Dictionary<XRHandJointID, Transform> jointMap, string rootName, Material materialToUse)
    {
        GameObject root = new GameObject(rootName);
        root.transform.SetParent(transform, false);

        foreach (XRHandJointID jointID in System.Enum.GetValues(typeof(XRHandJointID)))
        {
            if (jointID == XRHandJointID.Invalid)
                continue;

            GameObject jointObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            jointObject.name = jointID.ToString();
            jointObject.transform.SetParent(root.transform, false);
            jointObject.transform.localScale = Vector3.one * jointSize;

            Collider col = jointObject.GetComponent<Collider>();
            if (col != null)
                Destroy(col);

            Renderer renderer = jointObject.GetComponent<Renderer>();
            if (renderer != null && materialToUse != null)
                renderer.material = materialToUse;

            jointObject.SetActive(false);
            jointMap[jointID] = jointObject.transform;
        }
    }

    private void UpdateHandVisuals(XRHand hand, Dictionary<XRHandJointID, Transform> jointMap)
    {
        bool handTracked = hand.isTracked;

        foreach (var pair in jointMap)
        {
            Transform jointTransform = pair.Value;

            if (!handTracked)
            {
                jointTransform.gameObject.SetActive(false);
                continue;
            }

            XRHandJoint joint = hand.GetJoint(pair.Key);

            if (!joint.TryGetPose(out Pose pose))
            {
                jointTransform.gameObject.SetActive(false);
                continue;
            }

            jointTransform.gameObject.SetActive(true);
            jointTransform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
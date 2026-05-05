using UnityEngine;

public class ModelCenterOffset : MonoBehaviour
{
    [Header("Models to control")]
    [SerializeField] private Transform modelATransform;
    [SerializeField] private Transform modelBTransform;

    [Header("Model A position")]
    public Vector3 modelALocalPosition;

    [Header("Model B position")]
    public Vector3 modelBLocalPosition;

    private void Start()
    {
        ApplyPositions();
    }

    private void Update()
    {
        ApplyPositions();
    }

    private void OnValidate()
    {
        ApplyPositions();
    }

    private void ApplyPositions()
    {
        if (modelATransform != null)
            modelATransform.localPosition = modelALocalPosition;

        if (modelBTransform != null)
            modelBTransform.localPosition = modelBLocalPosition;
    }

    public void SetRuntimeTargets(Transform modelA, Transform modelB)
    {
        modelATransform = modelA;
        modelBTransform = modelB;
        ApplyPositions();
    }
}
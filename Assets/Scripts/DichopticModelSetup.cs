using System.Collections.Generic;
using UnityEngine;

public class DichopticModelSetup : MonoBehaviour
{
    [Header("Model assets")]
    [SerializeField] private GameObject modelAAsset;
    [SerializeField] private GameObject modelBAsset;

    [Header("Optional parents")]
    [SerializeField] private Transform modelAParent;
    [SerializeField] private Transform modelBParent;

    [Header("Maximum model size")]
    [Range(0.01f, 5f)]
    [SerializeField] private float maxModelSize = 0.25f;

    [Header("Template materials")]
    [SerializeField] private Material leftTemplateMaterial;
    [SerializeField] private Material rightTemplateMaterial;

    [Header("Runtime roots")]
    [SerializeField] private Transform modelsRoot;
    [SerializeField] private Transform modelPivot;

    private DichopticOpacityController opacityController;
    private ModelCenterOffset modelCenterOffset;

    private GameObject modelAInstance;
    private GameObject modelBInstance;

    private Vector3 modelABaseScale = Vector3.one;
    private Vector3 modelBBaseScale = Vector3.one;

    public Transform ModelsRoot => modelsRoot;
    public Transform ModelPivot => modelPivot;
    public Transform ModelATransform => modelAInstance != null ? modelAInstance.transform : null;
    public Transform ModelBTransform => modelBInstance != null ? modelBInstance.transform : null;

    private void Start()
    {
        opacityController = GetComponent<DichopticOpacityController>();
        modelCenterOffset = GetComponent<ModelCenterOffset>();

        EnsureRuntimeRoots();

        modelAInstance = CreateRuntimeModel(modelAAsset, modelAParent, leftTemplateMaterial, true);
        modelBInstance = CreateRuntimeModel(modelBAsset, modelBParent, rightTemplateMaterial, false);

        RebuildPivotAroundModels();

        Material[] modelAMaterials = modelAInstance != null ? CollectAllMaterials(modelAInstance) : null;
        Material[] modelBMaterials = modelBInstance != null ? CollectAllMaterials(modelBInstance) : null;

        if (opacityController != null)
        {
            opacityController.SetRuntimeTargets(modelAMaterials, modelBMaterials);
        }

        if (modelCenterOffset != null)
        {
            modelCenterOffset.SetRuntimeTargets(
                modelAInstance != null ? modelAInstance.transform : null,
                modelBInstance != null ? modelBInstance.transform : null
            );
        }
    }

    private void EnsureRuntimeRoots()
    {
        if (modelsRoot == null)
        {
            GameObject existingModels = GameObject.Find("Models");
            if (existingModels != null)
                modelsRoot = existingModels.transform;
            else
                modelsRoot = new GameObject("Models").transform;

            modelsRoot.SetParent(transform, false);
            modelsRoot.localPosition = Vector3.zero;
            modelsRoot.localRotation = Quaternion.identity;
            modelsRoot.localScale = Vector3.one;
        }

        if (modelPivot == null)
        {
            Transform existingPivot = modelsRoot.Find("ModelPivot");
            if (existingPivot != null)
                modelPivot = existingPivot;
            else
            {
                GameObject pivotObject = new GameObject("ModelPivot");
                modelPivot = pivotObject.transform;
                modelPivot.SetParent(modelsRoot, false);
                modelPivot.localPosition = Vector3.zero;
                modelPivot.localRotation = Quaternion.identity;
                modelPivot.localScale = Vector3.one;
            }
        }
    }

    private void RebuildPivotAroundModels()
    {
        Renderer[] renderers = modelPivot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            combinedBounds.Encapsulate(renderers[i].bounds);

        Vector3 worldCenter = combinedBounds.center;

        List<Transform> children = new List<Transform>();
        for (int i = 0; i < modelPivot.childCount; i++)
            children.Add(modelPivot.GetChild(i));

        foreach (Transform child in children)
            child.SetParent(modelsRoot, true);

        modelPivot.position = worldCenter;
        modelPivot.rotation = Quaternion.identity;

        foreach (Transform child in children)
            child.SetParent(modelPivot, true);
    }

    private void OnValidate()
    {
        maxModelSize = Mathf.Round(maxModelSize * 10f) / 10f;

        if (!Application.isPlaying)
            return;

        if (modelAInstance != null)
            ScaleModelToMaximumSize(modelAInstance, maxModelSize, modelABaseScale);

        if (modelBInstance != null)
            ScaleModelToMaximumSize(modelBInstance, maxModelSize, modelBBaseScale);

        if (modelPivot != null)
            RebuildPivotAroundModels();
    }

    private GameObject CreateRuntimeModel(GameObject modelAsset, Transform parent, Material templateMaterial, bool isModelA)
    {
        if (modelAsset == null)
        {
            Debug.LogWarning("A model asset is missing in DichopticModelSetup.");
            return null;
        }

        if (templateMaterial == null)
        {
            Debug.LogWarning("A template material is missing in DichopticModelSetup.");
            return null;
        }

        Transform spawnParent = parent != null ? parent : modelPivot;

        GameObject instance = Instantiate(modelAsset, spawnParent);
        instance.name = modelAsset.name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        ApplyTemplateMaterialToModel(instance, templateMaterial);

        if (isModelA)
            modelABaseScale = Vector3.one;
        else
            modelBBaseScale = Vector3.one;

        if (isModelA)
            ScaleModelToMaximumSize(instance, maxModelSize, modelABaseScale);
        else
            ScaleModelToMaximumSize(instance, maxModelSize, modelBBaseScale);

        return instance;
    }

    private void ScaleModelToMaximumSize(GameObject root, float targetMaximumSize, Vector3 baseScale)
    {
        if (root == null || targetMaximumSize <= 0f)
            return;

        root.transform.localScale = baseScale;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            combinedBounds.Encapsulate(renderers[i].bounds);

        float currentMaximumDimension = Mathf.Max(
            combinedBounds.size.x,
            combinedBounds.size.y,
            combinedBounds.size.z
        );

        if (currentMaximumDimension <= 0f)
            return;

        float scaleFactor = targetMaximumSize / currentMaximumDimension;
        root.transform.localScale = baseScale * scaleFactor;
    }

    private void ApplyTemplateMaterialToModel(GameObject root, Material templateMaterial)
    {
        if (root == null || templateMaterial == null)
            return;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer currentRenderer in renderers)
        {
            Material[] sourceSlots = currentRenderer.sharedMaterials;
            Material[] runtimeMaterials = new Material[sourceSlots.Length];

            for (int i = 0; i < sourceSlots.Length; i++)
            {
                Material sourceMaterial = sourceSlots[i];
                Material runtimeMaterial = new Material(templateMaterial);

                if (sourceMaterial != null)
                    runtimeMaterial.CopyPropertiesFromMaterial(sourceMaterial);

                CopyDichopticDefaults(templateMaterial, runtimeMaterial);
                runtimeMaterials[i] = runtimeMaterial;
            }

            currentRenderer.materials = runtimeMaterials;
        }
    }

    private Material[] CollectAllMaterials(GameObject root)
    {
        List<Material> materials = new List<Material>();

        if (root == null)
            return materials.ToArray();

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer currentRenderer in renderers)
            materials.AddRange(currentRenderer.materials);

        return materials.ToArray();
    }

    private void CopyDichopticDefaults(Material sourceTemplate, Material targetMaterial)
    {
        if (sourceTemplate == null || targetMaterial == null)
            return;

        if (sourceTemplate.HasProperty("_LeftAlpha") && targetMaterial.HasProperty("_LeftAlpha"))
            targetMaterial.SetFloat("_LeftAlpha", sourceTemplate.GetFloat("_LeftAlpha"));

        if (sourceTemplate.HasProperty("_RightAlpha") && targetMaterial.HasProperty("_RightAlpha"))
            targetMaterial.SetFloat("_RightAlpha", sourceTemplate.GetFloat("_RightAlpha"));

        if (sourceTemplate.HasProperty("_UseDichopticOpacity") && targetMaterial.HasProperty("_UseDichopticOpacity"))
            targetMaterial.SetFloat("_UseDichopticOpacity", sourceTemplate.GetFloat("_UseDichopticOpacity"));

        if (sourceTemplate.HasProperty("_DisplayIndex") && targetMaterial.HasProperty("_DisplayIndex"))
            targetMaterial.SetFloat("_DisplayIndex", sourceTemplate.GetFloat("_DisplayIndex"));
    }

    public string GetModelAName()
    {
        if (modelAInstance != null)
        {
            return modelAInstance.name;
        }

        if (modelAAsset != null)
        {
            return modelAAsset.name;
        }

        return "Model A";
    }

    public string GetModelBName()
    {
        if (modelBInstance != null)
        {
            return modelBInstance.name;
        }

        if (modelBAsset != null)
        {
            return modelBAsset.name;
        }

        return "Model B";
    }
}
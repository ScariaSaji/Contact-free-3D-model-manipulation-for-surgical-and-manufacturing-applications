using UnityEngine;

public class DichopticOpacityController : MonoBehaviour
{
    [Header("Runtime materials for current models")]
    [SerializeField] private Material[] modelAMaterials;
    [SerializeField] private Material[] modelBMaterials;

    [Header("Inspector toggle")]
    [SerializeField] private bool dichopticEnabled = true;

    [Header("Dichoptic ON - Model A alphas")]
    [Range(0f, 1f)][SerializeField] private float modelALeftAlphaOn = 1f;
    [Range(0f, 1f)][SerializeField] private float modelARightAlphaOn = 0f;

    [Header("Dichoptic ON - Model B alphas")]
    [Range(0f, 1f)][SerializeField] private float modelBLeftAlphaOn = 0f;
    [Range(0f, 1f)][SerializeField] private float modelBRightAlphaOn = 1f;

    [Header("Dichoptic OFF - Model A alphas")]
    [Range(0f, 1f)][SerializeField] private float modelALeftAlphaOff = 1f;
    [Range(0f, 1f)][SerializeField] private float modelARightAlphaOff = 1f;

    [Header("Dichoptic OFF - Model B alphas")]
    [Range(0f, 1f)][SerializeField] private float modelBLeftAlphaOff = 1f;
    [Range(0f, 1f)][SerializeField] private float modelBRightAlphaOff = 1f;

    private static readonly int LeftAlphaID = Shader.PropertyToID("_LeftAlpha");
    private static readonly int RightAlphaID = Shader.PropertyToID("_RightAlpha");

    public bool IsDichopticEnabled()
    {
        return dichopticEnabled;
    }

    private void Update()
    {
        ApplyValues();
    }

    private void OnValidate()
    {
        ApplyValues();
    }

    public void SetRuntimeTargets(Material[] materialsA, Material[] materialsB)
    {
        modelAMaterials = materialsA;
        modelBMaterials = materialsB;
        ApplyValues();
    }

    public void SetDichopticEnabled(bool enabled)
    {
        dichopticEnabled = enabled;
        ApplyValues();
    }

    public void ToggleDichopticMode()
    {
        dichopticEnabled = !dichopticEnabled;
        ApplyValues();
    }

    private void ApplyValues()
    {
        if (dichopticEnabled)
        {
            ApplyToMaterials(modelAMaterials, modelALeftAlphaOn, modelARightAlphaOn);
            ApplyToMaterials(modelBMaterials, modelBLeftAlphaOn, modelBRightAlphaOn);
        }
        else
        {
            ApplyToMaterials(modelAMaterials, modelALeftAlphaOff, modelARightAlphaOff);
            ApplyToMaterials(modelBMaterials, modelBLeftAlphaOff, modelBRightAlphaOff);
        }
    }

    private void ApplyToMaterials(Material[] mats, float leftAlpha, float rightAlpha)
    {
        if (mats == null)
            return;

        foreach (Material mat in mats)
        {
            if (mat == null)
                continue;

            if (mat.HasProperty(LeftAlphaID))
                mat.SetFloat(LeftAlphaID, leftAlpha);

            if (mat.HasProperty(RightAlphaID))
                mat.SetFloat(RightAlphaID, rightAlpha);
        }
    }
}
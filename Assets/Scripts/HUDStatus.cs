using TMPro;
using UnityEngine;

public class HUDStatus : MonoBehaviour
{
    [Header("GameObject References")]
    [SerializeField] private GameObject handTrackingManager;
    [SerializeField] private GameObject dichopticManager;

    [Header("UI Value Text References")]
    [SerializeField] private TMP_Text dichopticStatusText;
    [SerializeField] private TMP_Text precisionStatusText;
    [SerializeField] private TMP_Text modelANameText;
    [SerializeField] private TMP_Text modelBNameText;

    private ModelManipulation modelManipulation;
    private DichopticModelSetup modelSetup;
    private DichopticOpacityController opacityController;

    private void Start()
    {
        if (handTrackingManager != null)
        {
            modelManipulation = handTrackingManager.GetComponent<ModelManipulation>();
        }

        if (dichopticManager != null)
        {
            modelSetup = dichopticManager.GetComponent<DichopticModelSetup>();
            opacityController = dichopticManager.GetComponent<DichopticOpacityController>();
        }

        RefreshAll();
    }

    private void Update()
    {
        RefreshAll();
    }

    private void RefreshAll()
    {
        UpdateModelNameTexts();
        UpdatePrecisionText();
        UpdateDichopticText();
    }

    private void UpdateModelNameTexts()
    {
        if (modelSetup == null)
        {
            return;
        }

        if (modelANameText != null)
        {
            modelANameText.text = modelSetup.GetModelAName();
        }

        if (modelBNameText != null)
        {
            modelBNameText.text = modelSetup.GetModelBName();
        }
    }

    private void UpdatePrecisionText()
    {
        if (precisionStatusText == null)
        {
            return;
        }

        if (modelManipulation == null)
        {
            precisionStatusText.text = "OFF";
            return;
        }

        if (modelManipulation.IsPrecisionModeActive())
        {
            precisionStatusText.text = "ON";
        }
        else
        {
            precisionStatusText.text = "OFF";
        }
    }

    private void UpdateDichopticText()
    {
        if (dichopticStatusText == null)
        {
            return;
        }

        if (opacityController == null)
        {
            dichopticStatusText.text = "OFF";
            return;
        }

        if (opacityController.IsDichopticEnabled())
        {
            dichopticStatusText.text = "ON";
        }
        else
        {
            dichopticStatusText.text = "OFF";
        }
    }
}
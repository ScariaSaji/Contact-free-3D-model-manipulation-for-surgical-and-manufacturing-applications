using System.IO;
using UnityEngine;

public class ModelPositionCalibration : MonoBehaviour
{
    [System.Serializable]
    private class CalibrationData
    {
        public Vector3 modelALocalPosition;
        public Vector3 modelBLocalPosition;
    }

    [Header("Models to control")]
    [SerializeField] private Transform modelATransform;
    [SerializeField] private Transform modelBTransform;

    [Header("Current local positions")]
    public Vector3 modelALocalPosition;
    public Vector3 modelBLocalPosition;

    [Header("Step sizes")]
    public float coarseStep = 0.01f;
    public float fineStep = 0.001f;
    public bool useFineStep = false;

    [Header("Global keys")]
    [SerializeField] private KeyCode toggleStepModeKey = KeyCode.Tab;
    [SerializeField] private KeyCode saveCalibrationKey = KeyCode.F5;
    [SerializeField] private KeyCode loadCalibrationKey = KeyCode.F9;

    [Header("Model A keys")]
    [SerializeField] private KeyCode modelALeftKey = KeyCode.A;
    [SerializeField] private KeyCode modelARightKey = KeyCode.D;
    [SerializeField] private KeyCode modelAUpKey = KeyCode.W;
    [SerializeField] private KeyCode modelADownKey = KeyCode.S;
    [SerializeField] private KeyCode modelABackKey = KeyCode.Q;
    [SerializeField] private KeyCode modelAForwardKey = KeyCode.E;

    [Header("Model B keys")]
    [SerializeField] private KeyCode modelBLeftKey = KeyCode.J;
    [SerializeField] private KeyCode modelBRightKey = KeyCode.L;
    [SerializeField] private KeyCode modelBUpKey = KeyCode.I;
    [SerializeField] private KeyCode modelBDownKey = KeyCode.K;
    [SerializeField] private KeyCode modelBBackKey = KeyCode.U;
    [SerializeField] private KeyCode modelBForwardKey = KeyCode.O;

    [Header("Save file")]
    [SerializeField] private string fileName = "model_calibration.json";

    private string SavePath => Path.Combine(Application.persistentDataPath, fileName);

    private void Start()
    {
        CaptureCurrentPositionsIfEmpty();
        LoadCalibration();
        ApplyPositions();
    }

    private void Update()
    {
        float step = useFineStep ? fineStep : coarseStep;

        if (Input.GetKeyDown(toggleStepModeKey))
            useFineStep = !useFineStep;

        if (Input.GetKeyDown(saveCalibrationKey))
            SaveCalibration();

        if (Input.GetKeyDown(loadCalibrationKey))
        {
            LoadCalibration();
            ApplyPositions();
        }

        // Model A
        if (Input.GetKeyDown(modelALeftKey)) modelALocalPosition.x -= step;
        if (Input.GetKeyDown(modelARightKey)) modelALocalPosition.x += step;
        if (Input.GetKeyDown(modelAUpKey)) modelALocalPosition.y += step;
        if (Input.GetKeyDown(modelADownKey)) modelALocalPosition.y -= step;
        if (Input.GetKeyDown(modelABackKey)) modelALocalPosition.z -= step;
        if (Input.GetKeyDown(modelAForwardKey)) modelALocalPosition.z += step;

        // Model B
        if (Input.GetKeyDown(modelBLeftKey)) modelBLocalPosition.x -= step;
        if (Input.GetKeyDown(modelBRightKey)) modelBLocalPosition.x += step;
        if (Input.GetKeyDown(modelBUpKey)) modelBLocalPosition.y += step;
        if (Input.GetKeyDown(modelBDownKey)) modelBLocalPosition.y -= step;
        if (Input.GetKeyDown(modelBBackKey)) modelBLocalPosition.z -= step;
        if (Input.GetKeyDown(modelBForwardKey)) modelBLocalPosition.z += step;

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

    private void CaptureCurrentPositionsIfEmpty()
    {
        if (modelATransform != null && modelALocalPosition == Vector3.zero)
            modelALocalPosition = modelATransform.localPosition;

        if (modelBTransform != null && modelBLocalPosition == Vector3.zero)
            modelBLocalPosition = modelBTransform.localPosition;
    }

    public void SaveCalibration()
    {
        CalibrationData data = new CalibrationData
        {
            modelALocalPosition = modelALocalPosition,
            modelBLocalPosition = modelBLocalPosition
        };

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);
        Debug.Log("Calibration saved to: " + SavePath);
    }

    public void LoadCalibration()
    {
        if (!File.Exists(SavePath))
        {
            Debug.Log("No calibration file found at: " + SavePath);
            return;
        }

        string json = File.ReadAllText(SavePath);
        CalibrationData data = JsonUtility.FromJson<CalibrationData>(json);

        modelALocalPosition = data.modelALocalPosition;
        modelBLocalPosition = data.modelBLocalPosition;

        Debug.Log("Calibration loaded from: " + SavePath);
    }

    public void SetRuntimeTargets(Transform modelA, Transform modelB)
    {
        modelATransform = modelA;
        modelBTransform = modelB;
        ApplyPositions();
    }
}

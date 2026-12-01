using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SoilTestResultsUI : MonoBehaviour
{
    [Header("Panel & Controls")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private Button closeButton;

    [Header("Data Readout Text")]
    [SerializeField] private TMP_Text sampledFieldHeaderText;
    [SerializeField] private TMP_Text physicalPropertiesText;
    [SerializeField] private TMP_Text chemicalPropertiesText;

    private bool openedThisFrame;

    private void Awake()
    {
        closeButton.onClick.AddListener(CloseReport);

        if (!openedThisFrame && reportPanel != null && reportPanel != gameObject)
            reportPanel.SetActive(false);
    }

    private void Start()
    {
        SoilSamplingManager.Instance.SetUI(this);
    }

    private void Update()
    {
        if (reportPanel == null || !reportPanel.activeSelf)
            return;

        if (openedThisFrame)
        {
            openedThisFrame = false;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            CloseReport();
    }

    public void ShowReport(FieldData field)
    {
        if (field == null || reportPanel == null)
            return;

        openedThisFrame = true;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (sampledFieldHeaderText != null)
            sampledFieldHeaderText.text = $"Soil Test Report — {field.FieldName}";

        if (physicalPropertiesText != null)
            physicalPropertiesText.text = $"Texture: {field.SoilTypeName}\n" + $"Moisture: {field.SoilMoisture:F1}%\n" + $"Organic Matter: {field.OrganicMatter:F2}%\n" + $"Compaction: {field.Compaction:F2} g/cm³";

        if (chemicalPropertiesText != null)
            chemicalPropertiesText.text = $"pH: {field.PHValue:F2}\n" + $"Nitrogen (N): {field.NitrogenLevel:F1} kg/ha\n" + $"Phosphorus (P): {field.Phosphorus:F1} mg/kg\n" + $"Potassium (K): {field.Potassium:F1} mg/kg";

        reportPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        TabletManager.OnTabletToggled?.Invoke(true);
    }

    public void CloseReport()
    {
        if (reportPanel != null)
            reportPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        TabletManager.OnTabletToggled?.Invoke(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseReport);
    }
}
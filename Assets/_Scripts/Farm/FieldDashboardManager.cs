using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FieldDashboardManager : MonoBehaviour
{
    [Header("Panel & Core Controls")]
    [SerializeField] private GameObject dashboardPanel;
    [SerializeField] private Button closeButton;

    [Header("Telemetry UI")]
    [SerializeField] private TMP_Text fieldNameText;
    [SerializeField] private TMP_Text cropInfoText;
    [SerializeField] private TMP_Text cropRequirementsText;
    [SerializeField] private TMP_Text soilStatsText;
    [SerializeField] private TMP_Text weatherStatsText;
    [SerializeField] private TMP_Text warningText;

    private bool openedThisFrame;
    private FieldData activeField;

    private void Awake()
    {
        closeButton.onClick.AddListener(CloseDashboard);
    }

    private void OnEnable()
    {
        PlayerInteraction.OnFieldInteracted += OpenDashboard;
        PlayerInteraction.OnFieldLookAway += HandleLookAway;
    }

    private void OnDisable()
    {
        PlayerInteraction.OnFieldInteracted -= OpenDashboard;
        PlayerInteraction.OnFieldLookAway -= HandleLookAway;
    }

    private void Update()
    {
        if (!dashboardPanel.activeSelf)
            return;

        if (openedThisFrame)
        {
            openedThisFrame = false;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
        {
            CloseDashboard();
            return;
        }

        if (activeField != null)
            RefreshUI();
    }

    private void HandleLookAway()
    {
        if (dashboardPanel.activeSelf)
            CloseDashboard();
    }

    private void OpenDashboard(FieldData data)
    {
        activeField = data;
        openedThisFrame = true;
        RefreshUI();

        dashboardPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        TabletManager.OnTabletToggled?.Invoke(true);
    }

    public void CloseDashboard()
    {
        activeField = null;
        dashboardPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        TabletManager.OnTabletToggled?.Invoke(false);
    }

    private void RefreshUI()
    {
        fieldNameText.text = activeField.FieldName;
        CropSO equippedSeedCrop = HotbarManager.Instance != null ? HotbarManager.Instance.EquippedSeedCrop : null;

        if (activeField.HasActiveCrop)
        {
            cropInfoText.text = $"Crop: {activeField.CropType}\nStage: {activeField.GrowthStage} ({activeField.GrowthProgress:F1}%)\nHealth: {activeField.Health:F1}%";
            cropRequirementsText.text = activeField.ActiveCrop.GetFormattedRequirements();
        }
        else if (!activeField.IsPrepared)
        {
            cropInfoText.text = "Crop: Fallow\nSoil State: Unprepared\nHealth: --";
            cropRequirementsText.text = equippedSeedCrop != null ? $"Selected Seed: {equippedSeedCrop.CropName}\n{equippedSeedCrop.GetFormattedRequirements()}" : "Select a seed packet at the seed rack to view crop requirements.";
        }
        else
        {
            cropInfoText.text = "Crop: Fallow\nSoil State: Prepared\nHealth: --";

            if (equippedSeedCrop != null)
            {
                activeField.EvaluatePlantingConditions(equippedSeedCrop, out string conditionDetail);
                cropRequirementsText.text = $"Selected Seed: {equippedSeedCrop.CropName}\nPlanting Check: {conditionDetail}\n{equippedSeedCrop.GetFormattedRequirements()}";
            }
            else
                cropRequirementsText.text = "Select a seed packet at the seed rack to view crop requirements.";
        }

        soilStatsText.text = $"Soil: {activeField.SoilTypeName}\nMoisture: {activeField.SoilMoisture:F1}%\nNitrogen: {activeField.NitrogenLevel:F0} kg/ha";

        WeatherDataPoint currentWeather = WeatherDataManager.Manager != null ? WeatherDataManager.Manager.CurrentDataPoint : null;

        if (currentWeather != null)
            weatherStatsText.text = $"Condition: {currentWeather.weather}\nTemp: {currentWeather.temprature:F1} °C\nPrecip: {currentWeather.precipitation:F1} mm\nHumidity: {currentWeather.humidity:F0}%";
        else
            weatherStatsText.text = "Weather Data Unavailable";

        List<string> warnings = new List<string>();

        if (activeField.IsDroughtStressed)
            warnings.Add($"Drought Stress (< {activeField.ActiveCrop.OptimalMoistureRange.x:F0}%)");
        else if (activeField.IsWaterlogged)
            warnings.Add($"Waterlogged (> {activeField.ActiveCrop.OptimalMoistureRange.y:F0}%)");

        if (activeField.PestRisk > 30f)
            warnings.Add($"Pest Risk High ({activeField.PestRisk:F0}%)");

        if (warnings.Count > 0)
        {
            warningText.text = "WARNING: " + string.Join(" | ", warnings);
            warningText.color = Color.red;
        }
        else
        {
            warningText.text = "Status: Optimal";
            warningText.color = Color.green;
        }
    }

    private void OnDestroy()
    {
        closeButton.onClick.RemoveListener(CloseDashboard);
    }
}
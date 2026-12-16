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
        string historyBlock = FormatCropHistory(activeField);

        if (activeField.HasActiveCrop)
        {
            activeField.EvaluateRotation(activeField.ActiveCrop, out _, out _, out string activeRotationNote);
            float estYield = activeField.CalculateFinalYield(out float estPct, out _);
            float estQuality = activeField.CalculateCropQuality(out string estGrade, out _);

            cropInfoText.text = $"Crop: {activeField.CropType}\n" + $"Stage: {activeField.GrowthStage} ({activeField.GrowthProgress:F1}%)\n" + $"Maturity: {activeField.HarvestWindowLabel}\n" + $"Est. Yield: {estYield:F0} kg/ha ({estPct:F0}%) | Est. Quality: {estQuality:F0}% [{estGrade}]\n" + $"Health: {activeField.Health:F1}%\n" + $"Rotation: {activeRotationNote}\n" + $"{historyBlock}";
            cropRequirementsText.text = activeField.ActiveCrop.GetFormattedRequirements();
        }
        else if (!activeField.IsPrepared)
        {
            cropInfoText.text = $"Crop: Fallow\nSoil State: Unprepared\nHealth: --\n{historyBlock}";

            if (equippedSeedCrop != null)
            {
                activeField.EvaluateRotation(equippedSeedCrop, out _, out _, out string rotationPreview);
                cropRequirementsText.text = $"Selected Seed: {equippedSeedCrop.CropName}\nRotation Forecast: {rotationPreview}\n{equippedSeedCrop.GetFormattedRequirements()}";
            }
            else
                cropRequirementsText.text = "Select a seed packet at the seed rack to view crop requirements.";
        }
        else
        {
            cropInfoText.text = $"Crop: Fallow\nSoil State: Prepared\nHealth: --\n{historyBlock}";

            if (equippedSeedCrop != null)
            {
                activeField.EvaluatePlantingConditions(equippedSeedCrop, out string conditionDetail);
                activeField.EvaluateRotation(equippedSeedCrop, out _, out _, out string rotationPreview);
                cropRequirementsText.text = $"Selected Seed: {equippedSeedCrop.CropName}\nPlanting Check: {conditionDetail}\nRotation Forecast: {rotationPreview}\n{equippedSeedCrop.GetFormattedRequirements()}";
            }
            else
                cropRequirementsText.text = "Select a seed packet at the seed rack to view crop requirements.";
        }

        soilStatsText.text = $"Texture: {activeField.SoilTypeName}\n" + $"Moisture: {activeField.SoilMoisture:F1}% | Aeration: {activeField.SoilAerationPercent:F0}%\n" + $"NPK: N {activeField.NitrogenLevel:F0} kg/ha | P {activeField.Phosphorus:F0} | K {activeField.Potassium:F0}\n" + $"pH: {activeField.SoilPH:F1} (Nutrient Avail: {activeField.GetNutrientAvailabilityMultiplier() * 100f:F0}%)\n" + $"Compaction: {activeField.Compaction:F2} g/cm³";

        WeatherDataPoint currentWeather = WeatherDataManager.Instance != null ? WeatherDataManager.Instance.CurrentDataPoint : null;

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

        warnings.AddRange(activeField.GetSoilConditionWarnings());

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

    private string FormatCropHistory(FieldData field)
    {
        if (field.CropHistory == null || field.CropHistory.Count == 0)
            return "Season Review History: None recorded";

        List<string> entries = new List<string>();
        for (int i = 0; i < field.CropHistory.Count; i++)
        {
            CropHistoryRecord rec = field.CropHistory[i];
            string yieldSummary = (rec.mainYieldFactors != null && rec.mainYieldFactors.Count > 0) ? string.Join(", ", rec.mainYieldFactors) : "No factors recorded";

            if (rec.wasHarvested)
            {
                string qualitySummary = (rec.qualityFactors != null && rec.qualityFactors.Count > 0) ? string.Join(", ", rec.qualityFactors) : "No factors recorded";
                entries.Add($"{rec.seasonLabel}: {rec.cropName} — {rec.finalYieldKgHa:F0} kg/ha ({rec.yieldPotentialPercent:F0}%) | " + $"Quality: {rec.qualityScorePercent:F0}% [{rec.qualityGrade}]\n" + $"   Yield Factors: {yieldSummary}\n" + $"   Quality Factors: {qualitySummary}");
            }
            else
                entries.Add($"{rec.seasonLabel}: {rec.cropName} (Cleared — {yieldSummary})");
        }

        return "Season Review History:\n• " + string.Join("\n• ", entries);
    }

    private void OnDestroy()
    {
        closeButton.onClick.RemoveListener(CloseDashboard);
    }
}
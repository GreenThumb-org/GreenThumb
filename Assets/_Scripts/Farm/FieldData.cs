using System.Collections.Generic;
using UnityEngine;
using System.Globalization;

public enum PlantingConditionStatus
{
    Suitable,
    Risky,
    Unsuitable
}

public enum HarvestWindowStatus
{
    None,
    Growing,
    ApproachingMaturity,
    ReadyOptimal,
    Overripe
}

[RequireComponent(typeof(BoxCollider))]
public class FieldData : MonoBehaviour, IInteractable
{
    [Header("Field Identity")]
    [SerializeField] private string fieldName = "Field 01";

    [Header("Soil & Status")]
    [SerializeField] private float soilMoisturePercent = 45f;
    [SerializeField] private float organicMatterPercent = 3.0f;
    [SerializeField] private float nitrogenLevelKgHa = 120f;
    [SerializeField] private float phosphorusLevelKgHa = 45f;
    [SerializeField] private float potassiumLevelKgHa = 150f;
    [SerializeField] private float healthPercent = 100f;
    [SerializeField] private float pestRiskPercent = 0f;

    [Header("3D Visuals")]
    [SerializeField] private float rowSpacing = 1.5f;
    [SerializeField] private float plantSpacing = 1.2f;
    [SerializeField] private float edgeMargin = 1f;

    [Header("Soil Preparation")]
    [SerializeField] private MeshRenderer groundRenderer;
    [SerializeField] private Material unpreparedMaterial;
    [SerializeField] private Material preparedMaterial;
    [SerializeField] private float preparationDuration = 1.5f;
    [SerializeField] private float plantingDuration = 1.25f;

    [SerializeField] private float fertelizingDuration = 2f;
    [SerializeField] private float nitrogenPerApplication = 30f;
    [SerializeField] private float phosphorusPerApplication = 10f;
    [SerializeField] private float potassiumPerApplication = 15f;
    [SerializeField] private float maxNitrogenKgHa = 300f;

    [Header("Soil Hydrology & Irrigation")]
    private SoilTypeSO soilType;
    [SerializeField] private float irrigationDuration = 1.0f;
    [SerializeField] private float irrigationAmount = 10f;

    [Header("Soil Chemistry & Structure")]
    [SerializeField] private float phosphorusMgKg = 30f;
    [SerializeField] private float potassiumMgKg = 140f;
    [Range(4.0f, 9.0f)][SerializeField] private float pHValue = 6.8f;
    [Range(1.0f, 1.9f)][SerializeField] private float compactionGCm3 = 1.35f;

    [Header("Weed Management")]
    [Range(0f, 100f)][SerializeField] private float weedPressurePercent = 15f;
    [SerializeField] private int maxWeedPatches = 3;
    [SerializeField] private float weedRemovalDuration = 0.8f;
    [SerializeField] private GameObject weedPatchPrefab;

    [Header("Harvesting")]
    [SerializeField] private float harvestDuration = 1.5f;

    [Header("Crop Development & Yield")]
    [Tooltip("Minimum simulation hours accumulated before running crop growth, stress, and weed updates.")]
    [Min(1f)][SerializeField] private float cropDevelopmentIntervalHours = 3f;


    private float pendingDevHours;
    private float weightedTempSum;
    private float weightedHumiditySum;
    private float accumulatedPrecipMm;

    private float totalSeasonHours;
    private float droughtStressHours;
    private float waterloggedStressHours;
    private float heatStressHours;
    private float coldStressHours;
    private float nitrogenDeficitHours;
    private float weedCompetitionHours;
    private float legumeRotationBonusApplied;

    public float EstimatedYieldKgHa => CalculateFinalYield(out _, out _);

    private readonly List<WeedPatch> activeWeedPatches = new List<WeedPatch>();

    [SerializeField] private List<CropGrowthStage> growthStages = new List<CropGrowthStage>();

    public float WeedPressure => weedPressurePercent;
    public int ActiveWeedPatchCount => activeWeedPatches.Count;

    [Header("Rotation History")]
    [SerializeField] private int maxHistoryEntries = 6;

    private readonly List<CropHistoryRecord> cropHistory = new List<CropHistoryRecord>();

    public IReadOnlyList<CropHistoryRecord> CropHistory => cropHistory;
    public CropHistoryRecord LastGrownCrop => cropHistory.Count > 0 ? cropHistory[cropHistory.Count - 1] : null;

    [Header("Crop Inspection")]
    [SerializeField] private float cropInspectionDuration = 1.25f;

    private readonly List<CropObservationRecord> observationHistory = new List<CropObservationRecord>();

    public IReadOnlyList<CropObservationRecord> ObservationHistory => observationHistory;
    public CropObservationRecord LatestObservation => observationHistory.Count > 0 ? observationHistory[observationHistory.Count - 1] : null;
    public CropObservationRecord PreviousObservation => observationHistory.Count > 1 ? observationHistory[observationHistory.Count - 2] : null;

    private float overripeQualityPenalty;

    public float OverripeQualityPenalty => overripeQualityPenalty;
    public HarvestWindowStatus MaturityStatus => GetMaturityStatus();
    public string HarvestWindowLabel => GetHarvestWindowLabel();
    public bool IsInHarvestWindow => MaturityStatus == HarvestWindowStatus.ApproachingMaturity || MaturityStatus == HarvestWindowStatus.ReadyOptimal || MaturityStatus == HarvestWindowStatus.Overripe;

    public float Phosphorus => phosphorusMgKg;
    public float Potassium => potassiumMgKg;
    public float SoilPH => pHValue;
    public float OrganicMatter => organicMatterPercent;
    public float Compaction => compactionGCm3;
    public float SoilAerationPercent => GetSoilAerationPercent();


    private CropSO activeCrop;
    private float growthProgressPercent;
    private BoxCollider fieldCollider;
    private readonly List<Transform> spawnedCrops = new List<Transform>();
    private Transform spawnedCrop;
    private bool isPrepared;

    public SoilTypeSO SoilType => soilType;
    public string SoilTypeName => soilType != null ? soilType.soilName : "Loam (Default)";
    public bool IsDroughtStressed => HasActiveCrop && soilMoisturePercent < activeCrop.OptimalMoistureRange.x;
    public bool IsWaterlogged => HasActiveCrop && soilMoisturePercent > activeCrop.OptimalMoistureRange.y;

    public CropSO ActiveCrop => activeCrop;
    public string FieldName => fieldName;
    public bool HasActiveCrop => activeCrop != null;
    public string CropType => HasActiveCrop ? activeCrop.CropName : "Fallow (Empty)";
    public string GrowthStage => GetGrowthStageLabel();
    public float GrowthProgress => growthProgressPercent;
    public float SoilMoisture => soilMoisturePercent;
    public float OrganicMatterPercent => organicMatterPercent;
    public float NitrogenLevel => nitrogenLevelKgHa;
    public float PhosphorusLevel => phosphorusLevelKgHa;
    public float PotassiumLevel => potassiumLevelKgHa;
    public float Health => healthPercent;
    public float PestRisk => pestRiskPercent;

    public string TargetName => fieldName;
    public FieldData ParentField => this;
    public bool IsPrepared => isPrepared;

    private int seasonIrrigationCount;
    private float seasonIrrigationAdded;
    private int seasonFertilizerCount;
    private float seasonNitrogenApplied;
    private float seasonPhosphorusApplied;
    private float seasonPotassiumApplied;

    private float startSeasonNitrogenKgHa;
    private float startSeasonPhosphorusMgKg;
    private float startSeasonPotassiumMgKg;
    private float startSeasonMoisturePercent;

    private float peakPestRiskPercent;
    private float highPestHours;
    private bool frostEventOccurred;
    private string rotationPestSummary;

    private void Awake()
    {
        fieldCollider = GetComponent<BoxCollider>();
        if (groundRenderer == null)
            groundRenderer = GetComponent<MeshRenderer>();

        UpdateGroundVisual();
    }

    private void Start()
    {
        if (FieldManager.Instance != null)
            FieldManager.Instance.RegisterField(this);

        SyncWeedPatchVisuals();
    }

    public bool TryPrepareField()
    {
        if (HasActiveCrop || isPrepared)
            return false;

        isPrepared = true;
        weedPressurePercent = 0f;
        compactionGCm3 = Mathf.Max(1.15f, compactionGCm3 - 0.15f);
        ClearAllWeedPatches();
        UpdateGroundVisual();
        return true;
    }

    public bool TryPlantCrop(CropSO crop)
    {
        if (!isPrepared || HasActiveCrop || crop == null)
            return false;

        if (EvaluatePlantingConditions(crop, out _) == PlantingConditionStatus.Unsuitable)
            return false;

        activeCrop = crop;
        growthProgressPercent = 0f;
        overripeQualityPenalty = 0f;
        healthPercent = 100f;

        pendingDevHours = 0f;
        weightedTempSum = 0f;
        weightedHumiditySum = 0f;
        accumulatedPrecipMm = 0f;

        totalSeasonHours = 0f;
        droughtStressHours = 0f;
        waterloggedStressHours = 0f;
        heatStressHours = 0f;
        coldStressHours = 0f;
        nitrogenDeficitHours = 0f;
        weedCompetitionHours = 0f;
        legumeRotationBonusApplied = 0f;

        seasonIrrigationCount = 0;
        seasonIrrigationAdded = 0f;
        seasonFertilizerCount = 0;
        seasonNitrogenApplied = 0f;
        seasonPhosphorusApplied = 0f;
        seasonPotassiumApplied = 0f;

        startSeasonNitrogenKgHa = nitrogenLevelKgHa;
        startSeasonPhosphorusMgKg = phosphorusMgKg;
        startSeasonPotassiumMgKg = potassiumMgKg;
        startSeasonMoisturePercent = soilMoisturePercent;

        peakPestRiskPercent = 0f;
        highPestHours = 0f;
        frostEventOccurred = false;
        EvaluateRotation(crop, out _, out _, out rotationPestSummary);

        SpawnCropVisual();
        return true;
    }

    public PlantingConditionStatus EvaluatePlantingConditions(CropSO crop, out string detailMessage)
    {
        if (crop == null)
        {
            detailMessage = "No crop selected";
            return PlantingConditionStatus.Unsuitable;
        }

        WeatherDataPoint weather = WeatherDataManager.Instance != null ? WeatherDataManager.Instance.CurrentDataPoint : null;

        if (weather != null)
        {
            if (System.DateTime.TryParseExact(weather.time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTime currentDate))
            {
                int month = currentDate.Month;
                bool inSeason = crop.EarliestPlantingMonth <= crop.LatestPlantingMonth ? month >= crop.EarliestPlantingMonth && month <= crop.LatestPlantingMonth : month >= crop.EarliestPlantingMonth || month <= crop.LatestPlantingMonth;

                if (!inSeason)
                {
                    string startName = CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(crop.EarliestPlantingMonth);
                    string endName = CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(crop.LatestPlantingMonth);
                    string currentName = CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month);
                    detailMessage = $"Season {currentName} outside sowing window ({startName}–{endName})";
                    return PlantingConditionStatus.Unsuitable;
                }
            }

            if (weather.temprature < crop.MinPlantingTempC)
            {
                detailMessage = $"Soil/Air temp {weather.temprature:F1}°C below minimum {crop.MinPlantingTempC:F1}°C";
                return PlantingConditionStatus.Unsuitable;
            }
        }

        float minMoisture = crop.OptimalMoistureRange.x;
        float maxMoisture = crop.OptimalMoistureRange.y;

        if (soilMoisturePercent < minMoisture - 15f)
        {
            detailMessage = $"Moisture {soilMoisturePercent:F0}% too dry (Optimal {minMoisture:F0}–{maxMoisture:F0}%)";
            return PlantingConditionStatus.Unsuitable;
        }

        if (soilMoisturePercent > maxMoisture + 15f)
        {
            detailMessage = $"Moisture {soilMoisturePercent:F0}% waterlogged (Optimal {minMoisture:F0}–{maxMoisture:F0}%)";
            return PlantingConditionStatus.Unsuitable;
        }

        List<string> risks = new List<string>();

        if (weather != null && weather.temprature < crop.OptimalTempRangeC.x)
            risks.Add($"Cool temp {weather.temprature:F1}°C (Optimal {crop.OptimalTempRangeC.x:F0}–{crop.OptimalTempRangeC.y:F0}°C)");

        if (soilMoisturePercent < minMoisture || soilMoisturePercent > maxMoisture)
            risks.Add($"Moisture {soilMoisturePercent:F0}% outside optimal {minMoisture:F0}–{maxMoisture:F0}%");

        if (risks.Count > 0)
        {
            detailMessage = string.Join("; ", risks);
            return PlantingConditionStatus.Risky;
        }

        detailMessage = "Conditions suitable";
        return PlantingConditionStatus.Suitable;
    }

    public void ClearField(bool wasHarvested = false)
    {
        if (!HasActiveCrop)
            return;

        FinalizeAndResetField(wasHarvested);
    }

    private void UpdateGroundVisual()
    {
        if (groundRenderer == null)
            return;

        Material targetMat = isPrepared ? preparedMaterial : unpreparedMaterial;
        if (targetMat != null)
            groundRenderer.sharedMaterial = targetMat;
    }

    public float GetInteractionDuration(HotbarItemSO equippedItem)
    {
        if (equippedItem == null)
            return 0f;

        if (equippedItem.ToolType == ToolType.Spade && !HasActiveCrop && !isPrepared)
            return preparationDuration;

        if (equippedItem.ToolType == ToolType.WateringCan && soilMoisturePercent < 98f)
            return irrigationDuration;

        if (equippedItem.ToolType == ToolType.SoilTester && SoilSamplingManager.Instance != null)
            return SoilSamplingManager.Instance.GetInteractionDuration(this, PlayerInteraction.CurrentAimPoint);

        if (equippedItem.ToolType == ToolType.CropInspector && HasActiveCrop)
            return cropInspectionDuration;

        if (equippedItem.ToolType == ToolType.SeedPacket && CanInteract(equippedItem))
            return plantingDuration;

        if (equippedItem.ToolType == ToolType.FertilizerSpreader && CanInteract(equippedItem))
            return fertelizingDuration;

        if (IsHarvestTool(equippedItem.ToolType) && CanInteract(equippedItem))
            return harvestDuration;

        return 0f;
    }

    public void SimulateWeatherStep(WeatherDataPoint weather, float hoursElapsed = 1f)
    {
        if (weather == null)
            return;

        // 1. Immediate soil hydrology (rainfall & drainage)
        GetSoilHydrology(out float intakeFactor, out float fieldCapacity, out float drainageRatePerHour, out float evapMultiplier);

        float evaporation = Mathf.Max(0f, weather.temprature * 0.06f) * (1f - (weather.humidity / 100f)) * evapMultiplier * hoursElapsed;
        float rainfallGain = Mathf.Max(0f, weather.precipitation) * 1.5f * intakeFactor;
        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent + rainfallGain - evaporation, 0f, 100f);

        if (soilMoisturePercent > fieldCapacity)
        {
            float drained = Mathf.Min(soilMoisturePercent - fieldCapacity, drainageRatePerHour * hoursElapsed);
            soilMoisturePercent -= drained;
        }

        // 2. Accumulate weather over suitable intervals for crop/weed/nutrient updates
        pendingDevHours += hoursElapsed;
        weightedTempSum += weather.temprature * hoursElapsed;
        weightedHumiditySum += weather.humidity * hoursElapsed;
        accumulatedPrecipMm += Mathf.Max(0f, weather.precipitation);

        float pressureFactor = soilType != null ? soilType.pressureFactor : 0.02f;
        float regenRate = soilType != null ? soilType.compactionRegenerationRate : 0.0002f;

        if (weather.precipitation > 2f)
            compactionGCm3 = Mathf.Clamp(compactionGCm3 + (pressureFactor * 0.05f * weather.precipitation * hoursElapsed), 1.0f, 1.85f);
        else
            compactionGCm3 = Mathf.Clamp(compactionGCm3 - (regenRate * hoursElapsed), 1.0f, 1.85f);

        if (pendingDevHours < cropDevelopmentIntervalHours)
            return;

        float avgTemp = weightedTempSum / pendingDevHours;
        float avgHumidity = weightedHumiditySum / pendingDevHours;
        float intervalHours = pendingDevHours;

        pendingDevHours = 0f;
        weightedTempSum = 0f;
        weightedHumiditySum = 0f;
        accumulatedPrecipMm = 0f;

        RunCropDevelopmentStep(avgTemp, avgHumidity, intervalHours);
    }

    private void RunCropDevelopmentStep(float avgTempC, float avgHumidity, float intervalHours)
    {
        CropGrowthStage currentStage = HasActiveCrop ? activeCrop.GetCurrentStage(growthProgressPercent) : default;
        float waterMultiplier = HasActiveCrop ? currentStage.waterDemandMultiplier : 0f;
        float nitrogenMultiplier = HasActiveCrop ? currentStage.nitrogenDemandMultiplier : 0f;

        // Weed emergence & growth
        if (avgTempC > 6f && soilMoisturePercent > 20f)
        {
            float tempFactor = Mathf.Clamp01((avgTempC - 6f) / 18f);
            float moistureFactor = Mathf.Clamp01(soilMoisturePercent / 60f);
            float canopyShadingFactor = HasActiveCrop ? Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(growthProgressPercent / 100f)) : 1.15f;
            float weedGrowthPerHour = 0.65f * tempFactor * moistureFactor * canopyShadingFactor;

            weedPressurePercent = Mathf.Clamp(weedPressurePercent + (weedGrowthPerHour * intervalHours), 0f, 100f);
        }

        SyncWeedPatchVisuals();

        float weedCompetitionRatio = weedPressurePercent / 100f;

        // Crop & weed water/nitrogen consumption
        float cropWaterUse = HasActiveCrop ? activeCrop.WaterConsumptionPerHour * waterMultiplier * intervalHours : 0f;
        float weedWaterUse = weedCompetitionRatio * 0.25f * intervalHours;
        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent - cropWaterUse - weedWaterUse, 0f, 100f);

        float weedNitrogenUse = weedCompetitionRatio * 0.20f * intervalHours;
        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - weedNitrogenUse);

        if (!HasActiveCrop)
            return;

        totalSeasonHours += intervalHours;

        EvaluateRotation(activeCrop, out float rotationNitrogenMult, out float rotationPestRiskPerHour, out _);
        if (rotationNitrogenMult < 1f)
            legumeRotationBonusApplied = 1f - rotationNitrogenMult;

        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - (activeCrop.NitrogenConsumptionPerHour * nitrogenMultiplier * rotationNitrogenMult * intervalHours));

        float basePestChange = (avgHumidity > 75f && avgTempC > 18f) ? 0.5f : -0.2f;
        pestRiskPercent = Mathf.Clamp(pestRiskPercent + ((basePestChange + rotationPestRiskPerHour) * intervalHours), 0f, 100f);

        if (pestRiskPercent > peakPestRiskPercent)
            peakPestRiskPercent = pestRiskPercent;

        if (pestRiskPercent >= 45f)
            highPestHours += intervalHours;

        // Track seasonal condition hours & apply stress
        TrackConditionExposure(avgTempC, intervalHours);
        ApplyStress(avgTempC, intervalHours);

        // Temperature efficiency curve (optimal within OptimalTempRangeC, slower when cool or excessively hot)
        float tempEfficiency = 1f;
        if (avgTempC < activeCrop.OptimalTempRangeC.x)
            tempEfficiency = Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(activeCrop.BaseTempC, activeCrop.OptimalTempRangeC.x, avgTempC));
        else if (avgTempC > activeCrop.OptimalTempRangeC.y)
            tempEfficiency = Mathf.Lerp(1f, 0.50f, Mathf.InverseLerp(activeCrop.OptimalTempRangeC.y, activeCrop.HeatStressTempC + 5f, avgTempC));

        // Nutrient, root compaction & moisture development modifiers
        float nutrientAvailability = GetNutrientAvailabilityMultiplier();
        float effectiveNitrogenKgHa = nitrogenLevelKgHa * nutrientAvailability;
        float nitrogenRatio = activeCrop.RequiredNitrogenKgHa > 0f ? Mathf.Clamp01(effectiveNitrogenKgHa / (activeCrop.RequiredNitrogenKgHa * 0.5f)) : 1f;

        float nutrientGrowthFactor = Mathf.Lerp(0.55f, 1f, nitrogenRatio);
        float rootGrowthFactor = GetCompactionRootGrowthMultiplier();
        float stressGrowthFactor = healthPercent <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, healthPercent / 100f);
        float weedGrowthPenalty = Mathf.Lerp(1f, 0.60f, weedCompetitionRatio);

        float gddEarned = Mathf.Max(0f, avgTempC - activeCrop.BaseTempC) * (intervalHours / 24f);
        float growthStep = (gddEarned / activeCrop.RequiredGDD) * 100f * tempEfficiency * nutrientGrowthFactor * rootGrowthFactor * stressGrowthFactor * weedGrowthPenalty;
        growthProgressPercent = Mathf.Clamp(growthProgressPercent + growthStep, 0f, 150f);

        if (growthProgressPercent > activeCrop.MaxOptimalMaturityPercent && activeCrop.OverripeQualityLossPerHour > 0f)
            overripeQualityPenalty = Mathf.Clamp(overripeQualityPenalty + (activeCrop.OverripeQualityLossPerHour * intervalHours), 0f, 100f);

        UpdateCropVisualScale();
    }

    private void TrackConditionExposure(float avgTempC, float intervalHours)
    {
        if (soilMoisturePercent < activeCrop.OptimalMoistureRange.x)
            droughtStressHours += intervalHours;
        else if (soilMoisturePercent > activeCrop.OptimalMoistureRange.y)
            waterloggedStressHours += intervalHours;

        if (avgTempC > activeCrop.HeatStressTempC)
            heatStressHours += intervalHours;
        else if (avgTempC < activeCrop.OptimalTempRangeC.x)
            coldStressHours += intervalHours;

        if (nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.35f)
            nitrogenDeficitHours += intervalHours;

        if (weedPressurePercent > 35f)
            weedCompetitionHours += intervalHours;
    }

    private void ApplyStress(float currentTempC, float hoursElapsed)
    {
        if (currentTempC <= activeCrop.FrostLethalTempC)
        {
            healthPercent = 0f;
            frostEventOccurred = true;
            return;
        }

        float effectiveNitrogen = nitrogenLevelKgHa * GetNutrientAvailabilityMultiplier();
        bool poorAeration = GetSoilAerationPercent() < 25f;
        bool pHLockout = GetNutrientAvailabilityMultiplier() < 0.65f;

        bool isStressed = currentTempC > activeCrop.HeatStressTempC || soilMoisturePercent < activeCrop.OptimalMoistureRange.x || soilMoisturePercent > activeCrop.OptimalMoistureRange.y || effectiveNitrogen < activeCrop.RequiredNitrogenKgHa * 0.25f || weedPressurePercent > 70f || poorAeration || pHLockout;

        if (isStressed)
            healthPercent = Mathf.Clamp(healthPercent - (activeCrop.StressHealthPenaltyPerHour * hoursElapsed), 0f, 100f);
    }

    private void SpawnCropVisual()
    {
        if (activeCrop.CropPrefab == null)
            return;

        Bounds bounds = fieldCollider.bounds;
        Vector3 centerPos = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        GameObject instance = Instantiate(activeCrop.CropPrefab, centerPos, Quaternion.identity);
        spawnedCrop = instance.transform;

        CropInspectTarget inspectTarget = instance.GetComponent<CropInspectTarget>();
        if (inspectTarget == null)
            inspectTarget = instance.AddComponent<CropInspectTarget>();
        inspectTarget.Initialize(this);

        Collider[] childColliders = instance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < childColliders.Length; i++)
            if (childColliders[i].gameObject.layer == 0)
                childColliders[i].gameObject.layer = gameObject.layer;

        TestCropBillboard billboard = instance.GetComponentInChildren<TestCropBillboard>();
        if (billboard != null)
            billboard.Initialize(this);

        UpdateCropVisualScale();
    }

    private void UpdateCropVisualScale()
    {
        if (spawnedCrop == null)
            return;

        float scaleFactor = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(growthProgressPercent / 100f));
        spawnedCrop.localScale = Vector3.one * scaleFactor;
    }

    private string GetGrowthStageLabel()
    {
        if (!HasActiveCrop)
            return "None";

        return activeCrop.GetStageName(growthProgressPercent);
    }

    public bool CanInteract(HotbarItemSO equippedItem)
    {
        if (equippedItem == null)
            return false;

        switch (equippedItem.ToolType)
        {
            case ToolType.Spade:
                return !HasActiveCrop && !isPrepared;
            case ToolType.WateringCan:
                return soilMoisturePercent < 98f;
            case ToolType.SoilTester:
                return SoilSamplingManager.Instance != null && SoilSamplingManager.Instance.CanInteractWithField(this, PlayerInteraction.CurrentAimPoint);
            case ToolType.CropInspector:
                return HasActiveCrop;
            case ToolType.FertilizerSpreader:
                return nitrogenLevelKgHa < maxNitrogenKgHa;
            case ToolType.HandHoe:
                return false;
            case ToolType.SeedPacket:
                if (!isPrepared || HasActiveCrop || !equippedItem.IsSeed)
                    return false;
                return EvaluatePlantingConditions(equippedItem.AssociatedCrop, out _) != PlantingConditionStatus.Unsuitable;
            case ToolType.Sickle:
            case ToolType.DiggingFork:
                return HasActiveCrop && IsInHarvestWindow && IsCorrectHarvestToolForActiveCrop(equippedItem.ToolType);
            default:
                return false;
        }
    }

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        string inspectHint = $"[E] Inspect {fieldName}";

        if (equippedItem == null)
            return inspectHint;

        if (equippedItem.ToolType == ToolType.Spade)
        {
            if (HasActiveCrop)
                return $"Cannot prepare: Field occupied ({activeCrop.CropName})\n{inspectHint}";
            if (isPrepared)
                return $"Soil already prepared\n{inspectHint}";

            return $"[Hold LMB] Prepare Soil ({equippedItem.ItemName})\n{inspectHint}";
        }

        if (equippedItem.ToolType == ToolType.WateringCan)
        {
            if (soilMoisturePercent >= 98f)
                return $"Soil saturated ({soilMoisturePercent:F0}%)\n{inspectHint}";

            return $"[Hold LMB] Irrigate {fieldName} ({soilMoisturePercent:F0}%)\n{inspectHint}";
        }
        if (equippedItem.ToolType == ToolType.FertilizerSpreader)
        {
            return $"[Hold LMB] Fertilize {fieldName} (Potassium: {potassiumMgKg:F1} | Nitrogen: {nitrogenLevelKgHa:F1} | Phosphorus: {phosphorusMgKg:F1})\n{inspectHint}";
        }
        if (equippedItem.ToolType == ToolType.SoilTester && SoilSamplingManager.Instance != null)
            return $"{SoilSamplingManager.Instance.GetFieldPrompt(this, PlayerInteraction.CurrentAimPoint)}\n{inspectHint}";

        if (equippedItem.ToolType == ToolType.CropInspector)
        {
            if (!HasActiveCrop)
                return $"No crop planted to inspect\n{inspectHint}";

            return $"[Hold LMB] Examine {activeCrop.CropName} ({equippedItem.ItemName})\n{inspectHint}";
        }

        if (equippedItem.ToolType == ToolType.SeedPacket)
        {
            if (!equippedItem.IsSeed)
                return $"No valid crop assigned to seed packet\n{inspectHint}";
            if (HasActiveCrop)
                return $"Cannot plant: Field occupied ({activeCrop.CropName})\n{inspectHint}";
            if (!isPrepared)
                return $"Cannot plant: Soil unprepared\n{inspectHint}";

            PlantingConditionStatus status = EvaluatePlantingConditions(equippedItem.AssociatedCrop, out string detail);

            if (status == PlantingConditionStatus.Unsuitable)
                return $"Cannot plant {equippedItem.AssociatedCrop.CropName}: {detail}\n{inspectHint}";

            if (status == PlantingConditionStatus.Risky)
                return $"[Hold LMB] Plant {equippedItem.AssociatedCrop.CropName} (Risk: {detail})\n{inspectHint}";

            return $"[Hold LMB] Plant {equippedItem.AssociatedCrop.CropName}\n{inspectHint}";
        }

        if (equippedItem.ToolType == ToolType.FertilizerSpreader)
        {
            if (nitrogenLevelKgHa >= maxNitrogenKgHa)
                return $"Soil Nutrients Saturated (N: {nitrogenLevelKgHa:F0} kg/ha)\n{inspectHint}";

            return $"[Hold LMB] Fertilize {fieldName} (N: {nitrogenLevelKgHa:F0} kg/ha | P: {phosphorusMgKg:F0} | K: {potassiumMgKg:F0})\n{inspectHint}";
        }

        if (equippedItem.ToolType == ToolType.HandHoe)
        {
            if (activeWeedPatches.Count > 0)
                return $"Aim directly at a weed patch ({activeWeedPatches.Count} active) to hoe\n{inspectHint}";

            return $"No weed patches present\n{inspectHint}";
        }

        if (IsHarvestTool(equippedItem.ToolType))
        {
            if (!HasActiveCrop)
                return $"No crop to harvest\n{inspectHint}";

            if (!IsCorrectHarvestToolForActiveCrop(equippedItem.ToolType))
                return $"Cannot harvest {activeCrop.CropName} with {equippedItem.ItemName} (Requires {activeCrop.RequiredHarvestTool})\n{inspectHint}";

            if (!IsInHarvestWindow)
                return $"{activeCrop.CropName} not ready to harvest ({growthProgressPercent:F0}%)\n{inspectHint}";

            return $"[Hold LMB] Harvest {activeCrop.CropName} with {equippedItem.ItemName} ({HarvestWindowLabel})\n{inspectHint}";
        }

        if (!CanInteract(equippedItem))
            return inspectHint;

        return $"[LMB] Use {equippedItem.ItemName}\n{inspectHint}";
    }

    public bool TryIrrigate()
    {
        if (soilMoisturePercent >= 98f)
            return false;

        GetSoilHydrology(out float intakeFactor, out _, out _, out _);
        float previousMoisture = soilMoisturePercent;
        float addedMoisture = irrigationAmount * Mathf.Lerp(0.85f, 1.1f, intakeFactor);
        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent + addedMoisture, 0f, 100f);

        seasonIrrigationCount++;
        seasonIrrigationAdded += Mathf.Max(0f, soilMoisturePercent - previousMoisture);
        return true;
    }

    public bool TryFertilize()
    {
        if (nitrogenLevelKgHa >= maxNitrogenKgHa)
            return false;

        float nutrientRetention = soilType != null ? 1f - Mathf.Clamp01(soilType.soilNutrientLeachingFactor) : 1f;
        float addedN = Mathf.Min(maxNitrogenKgHa - nitrogenLevelKgHa, nitrogenPerApplication * nutrientRetention);
        float addedP = phosphorusPerApplication * nutrientRetention;
        float addedK = potassiumPerApplication * nutrientRetention;

        nitrogenLevelKgHa += addedN;
        phosphorusMgKg += addedP;
        potassiumMgKg += addedK;

        seasonFertilizerCount++;
        seasonNitrogenApplied += addedN;
        seasonPhosphorusApplied += addedP;
        seasonPotassiumApplied += addedK;

        return true;
    }

    private void GetSoilHydrology(out float intakeFactor, out float fieldCapacity, out float drainageRatePerHour, out float evapMultiplier)
    {
        if (soilType != null)
        {
            intakeFactor = soilType.waterIntakeFactor;
            fieldCapacity = soilType.fieldCapacityPercent;
            drainageRatePerHour = soilType.drainageRatePerHour;
            evapMultiplier = soilType.evaporationMultiplier;
        }
        else
        {
            intakeFactor = 0.85f;
            fieldCapacity = 65f;
            drainageRatePerHour = 2.5f;
            evapMultiplier = 1.00f;
        }

        if (compactionGCm3 > 1.40f)
        {
            float severity = Mathf.Clamp01((compactionGCm3 - 1.40f) / 0.40f);
            intakeFactor *= Mathf.Lerp(1f, 0.45f, severity);
            drainageRatePerHour *= Mathf.Lerp(1f, 0.35f, severity);
        }
    }

    public void Interact(InteractionContext context)
    {
        if (context.EquippedItem == null)
            return;

        if (context.EquippedItem.ToolType == ToolType.Spade)
            TryPrepareField();
        else if (context.EquippedItem.ToolType == ToolType.WateringCan)
            TryIrrigate();
        else if (context.EquippedItem.ToolType == ToolType.FertilizerSpreader)
            TryFertilize();
        else if (context.EquippedItem.ToolType == ToolType.SoilTester && SoilSamplingManager.Instance != null)
            SoilSamplingManager.Instance.HandleFieldSampleInteraction(this, context.HitPoint);
        else if (context.EquippedItem.ToolType == ToolType.CropInspector && HasActiveCrop)
        {
            CropObservationRecord latest = RecordCropObservation();
            CropInspectionUI ui = CropInspectionUI.Instance != null ? CropInspectionUI.Instance : FindFirstObjectByType<CropInspectionUI>(FindObjectsInactive.Include);

            if (ui != null && latest != null)
                ui.ShowObservation(this, latest, PreviousObservation);
        }
        else if (context.EquippedItem.ToolType == ToolType.SeedPacket && context.EquippedItem.IsSeed)
            TryPlantCrop(context.EquippedItem.AssociatedCrop);
        else if (IsHarvestTool(context.EquippedItem.ToolType) && CanInteract(context.EquippedItem))
            TryHarvestCrop(out _);
    }

    public CropObservationRecord RecordCropObservation()
    {
        if (!HasActiveCrop)
            return null;

        WeatherDataPoint weather = WeatherDataManager.Instance != null ? WeatherDataManager.Instance.CurrentDataPoint : null;
        string timestamp = weather != null && !string.IsNullOrEmpty(weather.time) ? weather.time : "Unknown Time";

        int pestCountPerTenLeaves = Mathf.RoundToInt((pestRiskPercent / 100f) * 12f);
        string pestObs;

        if (pestRiskPercent < 10f)
            pestObs = $"{pestCountPerTenLeaves} insects / 10 leaves — No visible chewing or stippling";
        else if (pestRiskPercent < 35f)
            pestObs = $"{pestCountPerTenLeaves} insects / 10 leaves — Scattered pin-hole stippling on leaf undersides";
        else if (pestRiskPercent < 65f)
            pestObs = $"{pestCountPerTenLeaves} insects / 10 leaves — Visible leaf-margin notching and frass specks";
        else
            pestObs = $"{pestCountPerTenLeaves} insects / 10 leaves — Heavy foliar chewing, webbing, and larval clusters";

        string weedObs;
        if (weedPressurePercent < 15f && activeWeedPatches.Count == 0)
            weedObs = $"Minimal ({weedPressurePercent:F0}%) — Clean seedbed, no established patches";
        else if (weedPressurePercent < 45f)
            weedObs = $"Light ({weedPressurePercent:F0}%, {activeWeedPatches.Count} patch) — Scattered inter-row emergence";
        else if (weedPressurePercent < 75f)
            weedObs = $"Moderate ({weedPressurePercent:F0}%, {activeWeedPatches.Count} patches) — Competing for moisture & nutrients";
        else
            weedObs = $"Heavy ({weedPressurePercent:F0}%, {activeWeedPatches.Count} patches) — Dense weed crowding across rows";

        CropObservationRecord record = new CropObservationRecord
        {
            timestamp = timestamp,
            cropName = activeCrop.CropName,
            growthStage = GrowthStage,
            growthProgressPercent = growthProgressPercent,
            canopyVigorPercent = healthPercent,
            pestCountPerTenLeaves = pestCountPerTenLeaves,
            pestObservation = pestObs,
            weedPressurePercent = weedPressurePercent,
            weedObservation = weedObs,
            observedSymptoms = BuildObservableSymptoms(weather)
        };

        observationHistory.Add(record);
        if (observationHistory.Count > 20)
            observationHistory.RemoveAt(0);

        return record;
    }

    private List<string> BuildObservableSymptoms(WeatherDataPoint weather)
    {
        List<string> symptoms = new List<string>();
        float tempC = weather != null ? weather.temprature : activeCrop.OptimalTempRangeC.x;

        if (soilMoisturePercent < activeCrop.OptimalMoistureRange.x || soilMoisturePercent > activeCrop.OptimalMoistureRange.y)
            symptoms.Add("Leaves drooping with inward margin curl");
        else if (tempC > activeCrop.HeatStressTempC)
            symptoms.Add("Midday leaf flagging and upward blade rolling");
        else
            symptoms.Add("Upright, turgid foliage with firm stems");

        if (nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.25f || soilMoisturePercent > activeCrop.OptimalMoistureRange.y + 10f)
            symptoms.Add("Pronounced yellowing (chlorosis) across older lower leaves");
        else if (nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.45f)
            symptoms.Add("Pale yellow-green tint along lower foliage");

        if (tempC <= activeCrop.FrostLethalTempC + 2f)
            symptoms.Add("Darkened, water-soaked or necrotic leaf tips");
        else if (tempC > activeCrop.HeatStressTempC)
            symptoms.Add("Bleached, papery scorching along upper leaf margins");

        if (weedPressurePercent >= 45f)
            symptoms.Add("Dense weed growth crowding crop base and shading lower stems");
        else if (weedPressurePercent >= 15f || activeWeedPatches.Count > 0)
            symptoms.Add("Scattered weed patches emerging between crop rows");

        if (symptoms.Count == 1 && symptoms[0].StartsWith("Upright"))
            symptoms.Add("Uniform green coloration; intact leaf margins");

        if (healthPercent <= 0f)
            symptoms.Add("Necrotic, collapsed plant tissue");
        else if (healthPercent < 40f)
            symptoms.Add("Severe foliar dieback and sparse stand");
        else if (healthPercent < 75f)
            symptoms.Add("Moderate canopy thinning and uneven leaf expansion");
        else
            symptoms.Add("Dense, uniform canopy structure");

        if (GetMaturityStatus() == HarvestWindowStatus.Overripe)
            symptoms.Add("Senescing golden-brown foliage and brittle seed pods/heads");

        List<string> soilWarnings = GetSoilConditionWarnings();
        for (int i = 0; i < soilWarnings.Count; i++)
            symptoms.Add(soilWarnings[i]);

        return symptoms;
    }

    public void EvaluateRotation(CropSO candidateCrop, out float nitrogenDemandMultiplier, out float extraPestRiskPerHour, out string summary)
    {
        nitrogenDemandMultiplier = 1f;
        extraPestRiskPerHour = 0f;

        if (candidateCrop == null || cropHistory.Count == 0)
        {
            summary = "No prior crop history (Baseline demand & pest pressure)";
            return;
        }

        CropHistoryRecord previous = cropHistory[cropHistory.Count - 1];
        bool sameExactCrop = previous.crop == candidateCrop || previous.cropName == candidateCrop.CropName;
        bool sameFamily = previous.cropFamily == candidateCrop.Family;

        // Check if the same crop was also grown 2 seasons ago (compounding soil-borne pressure)
        bool grownTwoSeasonsAgo = cropHistory.Count >= 2 &&
            (cropHistory[cropHistory.Count - 2].crop == candidateCrop || cropHistory[cropHistory.Count - 2].cropName == candidateCrop.CropName);

        List<string> notes = new List<string>();

        if (sameExactCrop)
        {
            float compoundFactor = grownTwoSeasonsAgo ? 1.5f : 1f;
            nitrogenDemandMultiplier = candidateCrop.RepeatNitrogenDemandMultiplier;
            extraPestRiskPerHour = candidateCrop.RepeatSameCropPestRiskPerHour * compoundFactor;

            if (extraPestRiskPerHour >= 0.4f)
                notes.Add($"High continuous-crop disease/pest buildup (+{extraPestRiskPerHour:F2}%/hr)");
            else if (extraPestRiskPerHour > 0f)
                notes.Add($"Mild continuous-crop pest buildup (+{extraPestRiskPerHour:F2}%/hr)");

            if (!Mathf.Approximately(nitrogenDemandMultiplier, 1f))
                notes.Add($"N demand x{nitrogenDemandMultiplier:F2}");
        }
        else if (sameFamily)
        {
            extraPestRiskPerHour = candidateCrop.RepeatSameFamilyPestRiskPerHour;
            if (extraPestRiskPerHour > 0f)
                notes.Add($"Shared {candidateCrop.Family} pest/disease carryover (+{extraPestRiskPerHour:F2}%/hr)");
        }
        else if (previous.cropFamily == CropFamily.Legume && candidateCrop.Family != CropFamily.Legume)
        {
            nitrogenDemandMultiplier = candidateCrop.AfterLegumeNitrogenMultiplier;
            extraPestRiskPerHour = -0.05f;
            notes.Add($"Follows Legume ({previous.cropName}): N demand x{nitrogenDemandMultiplier:F2}, lower pest carryover");
        }
        else
        {
            extraPestRiskPerHour = -0.03f;
            notes.Add($"Clean family break after {previous.cropName}");
        }

        summary = notes.Count > 0 ? string.Join("; ", notes) : "Neutral rotation";
    }

    private string GetCurrentSeasonLabel()
    {
        if (TimeManager.Instance != null)
            return $"Year {TimeManager.Instance.CurrentYear} — {TimeManager.Instance.CurrentSeason}";

        WeatherDataPoint weather = WeatherDataManager.Instance != null ? WeatherDataManager.Instance.CurrentDataPoint : null;
        if (weather != null && System.DateTime.TryParseExact(weather.time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTime dt))
        {
            string season = dt.Month switch
            {
                3 or 4 or 5 => "Spring",
                6 or 7 or 8 => "Summer",
                9 or 10 or 11 => "Autumn",
                _ => "Winter"
            };
            return $"{season} {dt.Year}";
        }

        return "Prior Season";
    }

    public void RemoveWeedPatch(WeedPatch patch)
    {
        if (patch == null)
            return;

        activeWeedPatches.Remove(patch);
        Destroy(patch.gameObject);

        if (activeWeedPatches.Count == 0)
            weedPressurePercent = 0f;
        else
        {
            float reductionPerPatch = 100f / Mathf.Max(1, maxWeedPatches);
            weedPressurePercent = Mathf.Max(0f, weedPressurePercent - reductionPerPatch);
        }
    }

    public void ApplyWinterOffSeasonTransition()
    {
        if (HasActiveCrop)
            ClearField(wasHarvested: false);

        observationHistory.Clear();
        weedPressurePercent *= 0.5f;
        SyncWeedPatchVisuals();
    }

    private void ClearAllWeedPatches()
    {
        for (int i = 0; i < activeWeedPatches.Count; i++)
            if (activeWeedPatches[i] != null)
                Destroy(activeWeedPatches[i].gameObject);

        activeWeedPatches.Clear();
    }

    private void SyncWeedPatchVisuals()
    {
        for (int i = activeWeedPatches.Count - 1; i >= 0; i--)
            if (activeWeedPatches[i] == null)
                activeWeedPatches.RemoveAt(i);

        int desiredPatches = 0;
        if (weedPressurePercent >= 75f)
            desiredPatches = Mathf.Min(3, maxWeedPatches);
        else if (weedPressurePercent >= 45f)
            desiredPatches = Mathf.Min(2, maxWeedPatches);
        else if (weedPressurePercent >= 15f)
            desiredPatches = Mathf.Min(1, maxWeedPatches);

        while (activeWeedPatches.Count < desiredPatches)
            SpawnWeedPatch();
    }

    private void SpawnWeedPatch()
    {
        if (fieldCollider == null)
            fieldCollider = GetComponent<BoxCollider>();

        Bounds bounds = fieldCollider.bounds;
        Vector3 center = bounds.center;
        Vector3 spawnPos = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        // Pick a point inside the field separated from the center crop and other weed patches
        for (int attempt = 0; attempt < 15; attempt++)
        {
            float rx = Random.Range(bounds.min.x + edgeMargin, bounds.max.x - edgeMargin);
            float rz = Random.Range(bounds.min.z + edgeMargin, bounds.max.z - edgeMargin);
            Vector3 candidate = new Vector3(rx, bounds.max.y, rz);

            if (Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(center.x, center.z)) < 1.2f)
                continue;

            bool tooClose = false;
            for (int i = 0; i < activeWeedPatches.Count; i++)
            {
                if (activeWeedPatches[i] != null && Vector3.Distance(activeWeedPatches[i].transform.position, candidate) < 1.5f)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose)
            {
                spawnPos = candidate;
                break;
            }
        }

        GameObject weedObj;
        if (weedPatchPrefab != null)
            weedObj = Instantiate(weedPatchPrefab, spawnPos, Quaternion.identity, transform);
        else
        {
            weedObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            weedObj.name = "WeedPatch_Placeholder";
            weedObj.transform.SetParent(transform);
            weedObj.transform.position = spawnPos + Vector3.up * 0.15f;
            weedObj.transform.localScale = new Vector3(0.55f, 0.3f, 0.55f);

            Renderer rend = weedObj.GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = new Color(0.85f, 0.15f, 0.15f);
        }

        weedObj.layer = gameObject.layer;
        Collider[] cols = weedObj.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].gameObject.layer = gameObject.layer;

        WeedPatch patch = weedObj.GetComponent<WeedPatch>();
        if (patch == null)
            patch = weedObj.AddComponent<WeedPatch>();

        patch.Initialize(this, weedRemovalDuration);
        activeWeedPatches.Add(patch);
    }

    public HarvestWindowStatus GetMaturityStatus()
    {
        if (!HasActiveCrop)
            return HarvestWindowStatus.None;

        if (growthProgressPercent > activeCrop.MaxOptimalMaturityPercent)
            return HarvestWindowStatus.Overripe;

        if (growthProgressPercent >= 100f)
            return HarvestWindowStatus.ReadyOptimal;

        if (growthProgressPercent >= activeCrop.ApproachingMaturityPercent)
            return HarvestWindowStatus.ApproachingMaturity;

        return HarvestWindowStatus.Growing;
    }

    private string GetHarvestWindowLabel()
    {
        switch (GetMaturityStatus())
        {
            case HarvestWindowStatus.ApproachingMaturity:
                return $"Approaching Maturity ({growthProgressPercent:F0}% — Early Harvest Possible)";
            case HarvestWindowStatus.ReadyOptimal:
                return $"Ready to Harvest (Optimal Window: {growthProgressPercent:F0}% / {activeCrop.MaxOptimalMaturityPercent:F0}%)";
            case HarvestWindowStatus.Overripe:
                return activeCrop.OverripeQualityLossPerHour > 0f ? $"Overripe ({growthProgressPercent:F0}% — Quality Degrading)" : $"Mature / Holding ({growthProgressPercent:F0}%)";
            case HarvestWindowStatus.Growing:
                return $"Developing ({growthProgressPercent:F0}% / 100%)";
            default:
                return "No Crop";
        }
    }

    public float CalculateFinalYield(out float yieldPotentialPercent, out List<string> mainFactors)
    {
        mainFactors = new List<string>();

        if (!HasActiveCrop || healthPercent <= 0f)
        {
            yieldPotentialPercent = 0f;
            if (HasActiveCrop && healthPercent <= 0f)
                mainFactors.Add("Crop failure (0% plant health)");
            return 0f;
        }

        float safeSeasonHours = Mathf.Max(1f, totalSeasonHours);

        float healthMult = Mathf.Lerp(0.15f, 1f, healthPercent / 100f);
        if (healthPercent < 80f)
            mainFactors.Add($"Reduced canopy health ({healthPercent:F0}% vigor)");

        float droughtRatio = Mathf.Clamp01(droughtStressHours / safeSeasonHours);
        float waterlogRatio = Mathf.Clamp01(waterloggedStressHours / safeSeasonHours);
        float waterMult = Mathf.Clamp(1f - (droughtRatio * 0.35f) - (waterlogRatio * 0.30f), 0.45f, 1f);

        if (droughtRatio >= 0.15f)
            mainFactors.Add($"Drought stress ({droughtStressHours:F0}h below optimal moisture)");
        if (waterlogRatio >= 0.15f)
            mainFactors.Add($"Waterlogging ({waterloggedStressHours:F0}h excess moisture)");

        float heatRatio = Mathf.Clamp01(heatStressHours / safeSeasonHours);
        float coldRatio = Mathf.Clamp01(coldStressHours / safeSeasonHours);
        float tempMult = Mathf.Clamp(1f - (heatRatio * 0.30f) - (coldRatio * 0.15f), 0.50f, 1f);

        if (heatRatio >= 0.12f)
            mainFactors.Add($"Heat stress ({heatStressHours:F0}h above {activeCrop.HeatStressTempC:F0}°C)");
        if (coldRatio >= 0.25f)
            mainFactors.Add($"Cool growing temperatures ({coldStressHours:F0}h below optimal)");

        float nitrogenExposurePenalty = Mathf.Clamp01(nitrogenDeficitHours / safeSeasonHours) * 0.25f;
        float nutrientAvailability = GetNutrientAvailabilityMultiplier();
        float effectiveNitrogen = nitrogenLevelKgHa * nutrientAvailability;
        float currentNitrogenFactor = activeCrop.RequiredNitrogenKgHa > 0f ? Mathf.Lerp(0.75f, 1.05f, Mathf.Clamp01(effectiveNitrogen / activeCrop.RequiredNitrogenKgHa)) : 1f;
        float soilMult = IsSoilPreferredForActiveCrop() ? 1f : activeCrop.NonPreferredSoilYieldMultiplier;
        float rootCompactionMult = GetCompactionRootGrowthMultiplier();
        float nutrientAndSoilMult = Mathf.Clamp((currentNitrogenFactor - nitrogenExposurePenalty) * soilMult * rootCompactionMult, 0.40f, 1.08f);

        if (nutrientAvailability < 0.90f)
            mainFactors.Add($"Soil pH {pHValue:F1} reduced nutrient availability to {nutrientAvailability * 100f:F0}%");
        if (rootCompactionMult < 0.95f)
            mainFactors.Add($"Root restriction from soil compaction ({compactionGCm3:F2} g/cm³)");

        if (nitrogenDeficitHours / safeSeasonHours >= 0.15f || nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.35f)
            mainFactors.Add($"Nitrogen limitation ({nitrogenLevelKgHa:F0} kg/ha remaining)");
        if (!IsSoilPreferredForActiveCrop() && soilType != null)
            mainFactors.Add($"Suboptimal soil texture ({soilType.soilName})");
        if (legumeRotationBonusApplied > 0f)
            mainFactors.Add($"Legume rotation nitrogen benefit (-{legumeRotationBonusApplied * 100f:F0}% N demand)");

        float weedRatio = Mathf.Clamp01(weedCompetitionHours / safeSeasonHours);
        float weedMult = Mathf.Lerp(1f, 0.65f, weedRatio);
        if (weedRatio >= 0.15f || weedPressurePercent >= 40f)
            mainFactors.Add($"Weed competition ({weedPressurePercent:F0}% current cover)");

        float timingMult = 1f;
        HarvestWindowStatus status = GetMaturityStatus();
        if (status == HarvestWindowStatus.ApproachingMaturity)
        {
            timingMult = Mathf.Clamp(growthProgressPercent / 100f, 0.75f, 0.99f);
            mainFactors.Add($"Early harvest ({growthProgressPercent:F0}% maturity)");
        }
        else if (status == HarvestWindowStatus.Overripe && activeCrop.OverripeQualityLossPerHour > 0f)
        {
            float excessPct = growthProgressPercent - activeCrop.MaxOptimalMaturityPercent;
            timingMult = Mathf.Clamp(1f - (excessPct * 0.005f), 0.70f, 1f);
            mainFactors.Add($"Overripe harvest shatter/loss ({growthProgressPercent:F0}% maturity)");
        }

        float combinedMultiplier = Mathf.Clamp(healthMult * waterMult * tempMult * nutrientAndSoilMult * weedMult * timingMult, 0f, 1.15f);
        yieldPotentialPercent = combinedMultiplier * 100f;
        float finalYieldKgHa = activeCrop.BaseYieldKgHa * combinedMultiplier;

        if (mainFactors.Count == 0)
            mainFactors.Add("Favorable weather, soil moisture, and nutrient supply");

        return finalYieldKgHa;
    }

    private bool IsSoilPreferredForActiveCrop()
    {
        if (activeCrop == null || soilType == null)
            return true;

        SoilTypeSO preferedSoil = SoilSamplingManager.Instance.GetSoilTypeSO(activeCrop.PreferredSoil);
        if (preferedSoil != null)
            return preferedSoil == soilType;

        string normalizedFieldSoil = soilType.soilType.ToString();
        string normalizedPreferred = activeCrop.PreferredSoil.ToString();
        return string.Equals(normalizedFieldSoil, normalizedPreferred, System.StringComparison.OrdinalIgnoreCase);
    }

    public float CalculateCropQuality(out string qualityGrade, out List<string> qualityFactors)
    {
        qualityFactors = new List<string>();

        if (!HasActiveCrop || healthPercent <= 0f)
        {
            qualityGrade = "Failed";
            if (HasActiveCrop && healthPercent <= 0f)
                qualityFactors.Add("Necrotic / dead crop tissue");
            return 0f;
        }

        float quality = 100f;
        float safeSeasonHours = Mathf.Max(1f, totalSeasonHours);

        HarvestWindowStatus status = GetMaturityStatus();
        if (status == HarvestWindowStatus.ApproachingMaturity)
        {
            float earlyPenalty = (100f - growthProgressPercent) * 1.2f;
            quality -= earlyPenalty;
            qualityFactors.Add($"Immature harvest ({growthProgressPercent:F0}% maturity, -{earlyPenalty:F0}%)");
        }
        else if (status == HarvestWindowStatus.Overripe && overripeQualityPenalty > 0f)
        {
            quality -= overripeQualityPenalty;
            qualityFactors.Add($"Overripe field deterioration (-{overripeQualityPenalty:F0}%)");
        }

        WeatherDataPoint weather = WeatherDataManager.Instance != null ? WeatherDataManager.Instance.CurrentDataPoint : null;
        if (weather != null && (weather.precipitation > 0.5f || weather.humidity > 85f))
        {
            float wetHarvestPenalty = weather.precipitation > 0.5f ? 10f : 5f;
            quality -= wetHarvestPenalty;
            qualityFactors.Add($"Damp harvest weather ({weather.humidity:F0}% RH / {weather.precipitation:F1} mm rain, -{wetHarvestPenalty:F0}%)");
        }

        float heatRatio = Mathf.Clamp01(heatStressHours / safeSeasonHours);
        if (heatRatio >= 0.12f)
        {
            float heatPenalty = heatRatio * 22f;
            quality -= heatPenalty;
            qualityFactors.Add($"Heat-induced grain/tuber blemishes ({heatStressHours:F0}h > {activeCrop.HeatStressTempC:F0}°C, -{heatPenalty:F0}%)");
        }

        float coldRatio = Mathf.Clamp01(coldStressHours / safeSeasonHours);
        if (coldRatio >= 0.25f)
        {
            float coldPenalty = coldRatio * 14f;
            quality -= coldPenalty;
            qualityFactors.Add($"Cool-weather uneven ripening ({coldStressHours:F0}h below optimal, -{coldPenalty:F0}%)");
        }

        if (pestRiskPercent >= 15f)
        {
            float pestPenalty = pestRiskPercent * 0.30f;
            quality -= pestPenalty;
            qualityFactors.Add($"Insect/pest feeding blemishes (-{pestPenalty:F0}%)");
        }

        float droughtRatio = Mathf.Clamp01(droughtStressHours / safeSeasonHours);
        if (droughtRatio >= 0.20f)
        {
            float droughtPenalty = droughtRatio * 18f;
            quality -= droughtPenalty;
            qualityFactors.Add($"Drought shriveling ({droughtStressHours:F0}h dry stress, -{droughtPenalty:F0}%)");
        }

        float waterlogRatio = Mathf.Clamp01(waterloggedStressHours / safeSeasonHours);
        if (waterlogRatio >= 0.20f)
        {
            float waterlogPenalty = waterlogRatio * 15f;
            quality -= waterlogPenalty;
            qualityFactors.Add($"Excess moisture rot/blemishes ({waterloggedStressHours:F0}h wet stress, -{waterlogPenalty:F0}%)");
        }

        if (healthPercent < 85f)
        {
            float healthPenalty = (100f - healthPercent) * 0.35f;
            quality -= healthPenalty;
            qualityFactors.Add($"Stress-weakened stand ({healthPercent:F0}% vigor, -{healthPenalty:F0}%)");
        }

        quality = Mathf.Clamp(quality, 0f, 100f);

        if (quality >= 85f)
            qualityGrade = "Grade A (Premium)";
        else if (quality >= 65f)
            qualityGrade = "Grade B (Standard)";
        else if (quality >= 40f)
            qualityGrade = "Grade C (Processing)";
        else
            qualityGrade = "Below Grade (Feed/Cull)";

        if (qualityFactors.Count == 0)
            qualityFactors.Add("Optimal harvest maturity and low weather/pest stress");

        return quality;
    }

    public bool TryHarvestCrop(out CropHistoryRecord harvestRecord)
    {
        harvestRecord = null;

        if (!HasActiveCrop || !IsInHarvestWindow)
            return false;

        Vector3 harvestPos = spawnedCrop != null ? spawnedCrop.position : fieldCollider.bounds.center;
        harvestRecord = FinalizeAndResetField(true);

        return harvestRecord != null;
    }

    private CropHistoryRecord FinalizeAndResetField(bool wasHarvested)
    {
        if (pendingDevHours > 0f)
        {
            RunCropDevelopmentStep(weightedTempSum / pendingDevHours, weightedHumiditySum / pendingDevHours, pendingDevHours);
            pendingDevHours = 0f;
            weightedTempSum = 0f;
            weightedHumiditySum = 0f;
            accumulatedPrecipMm = 0f;
        }

        float finalYield = 0f;
        float yieldPct = 0f;
        float finalQuality = 0f;
        string qualityGrade = "N/A";
        List<string> yieldFactors;
        List<string> qualityFactors;

        if (wasHarvested)
        {
            finalYield = CalculateFinalYield(out yieldPct, out yieldFactors);
            finalQuality = CalculateCropQuality(out qualityGrade, out qualityFactors);
        }
        else
        {
            yieldFactors = new List<string> { "Field cleared prior to harvest" };
            qualityFactors = new List<string> { "Not harvested" };
        }

        CropHistoryRecord record = new CropHistoryRecord
        {
            fieldName = fieldName,
            yearNumber = TimeManager.Instance != null ? TimeManager.Instance.CurrentYear : 1,
            crop = activeCrop,
            cropName = activeCrop.CropName,
            cropFamily = activeCrop.Family,
            seasonLabel = GetCurrentSeasonLabel(),
            harvestTimingLabel = HarvestWindowLabel,
            wasHarvested = wasHarvested,
            finalYieldKgHa = finalYield,
            yieldPotentialPercent = yieldPct,
            qualityScorePercent = finalQuality,
            qualityGrade = qualityGrade,
            irrigationCount = seasonIrrigationCount,
            totalIrrigationAddedPercent = seasonIrrigationAdded,
            fertilizerCount = seasonFertilizerCount,
            totalNitrogenAppliedKgHa = seasonNitrogenApplied,
            totalPhosphorusAppliedMgKg = seasonPhosphorusApplied,
            totalPotassiumAppliedMgKg = seasonPotassiumApplied,
            nitrogenDeltaKgHa = nitrogenLevelKgHa - startSeasonNitrogenKgHa,
            phosphorusDeltaMgKg = phosphorusMgKg - startSeasonPhosphorusMgKg,
            potassiumDeltaMgKg = potassiumMgKg - startSeasonPotassiumMgKg,
            moistureDeltaPercent = soilMoisturePercent - startSeasonMoisturePercent,
            peakPestRiskPercent = peakPestRiskPercent,
            pestDiseaseSummary = BuildPestDiseaseSummary(),
            mainYieldFactors = yieldFactors,
            qualityFactors = qualityFactors,
            stressEvents = BuildSeasonStressExplanations()
        };

        cropHistory.Add(record);
        if (cropHistory.Count > maxHistoryEntries)
            cropHistory.RemoveAt(0);

        if (wasHarvested && activeCrop.PostHarvestNitrogenCarryoverKgHa > 0f)
            nitrogenLevelKgHa += activeCrop.PostHarvestNitrogenCarryoverKgHa;

        activeCrop = null;
        growthProgressPercent = 0f;
        overripeQualityPenalty = 0f;
        healthPercent = 100f;
        pestRiskPercent = 0f;
        isPrepared = false;

        totalSeasonHours = 0f;
        droughtStressHours = 0f;
        waterloggedStressHours = 0f;
        heatStressHours = 0f;
        coldStressHours = 0f;
        nitrogenDeficitHours = 0f;
        weedCompetitionHours = 0f;
        legumeRotationBonusApplied = 0f;

        observationHistory.Clear();
        weedPressurePercent *= 0.25f;
        SyncWeedPatchVisuals();
        UpdateGroundVisual();

        if (spawnedCrop != null)
        {
            Destroy(spawnedCrop.gameObject);
            spawnedCrop = null;
        }

        return record;
    }

    private bool IsHarvestTool(ToolType type)
    {
        return type == ToolType.Sickle || type == ToolType.DiggingFork;
    }

    private bool IsCorrectHarvestToolForActiveCrop(ToolType equippedTool)
    {
        return HasActiveCrop && IsHarvestTool(equippedTool) && activeCrop.RequiredHarvestTool == equippedTool;
    }

    private string BuildPestDiseaseSummary()
    {
        string pressureLevel = peakPestRiskPercent switch
        {
            < 15f => $"Low pest/disease pressure (peak {peakPestRiskPercent:F0}%)",
            < 45f => $"Moderate pest activity (peak {peakPestRiskPercent:F0}%, {highPestHours:F0}h elevated risk)",
            _ => $"High pest/disease outbreak (peak {peakPestRiskPercent:F0}%, {highPestHours:F0}h damaging pressure)"
        };

        if (!string.IsNullOrEmpty(rotationPestSummary))
            return $"{pressureLevel} — {rotationPestSummary}";

        return pressureLevel;
    }

    private List<string> BuildSeasonStressExplanations()
    {
        List<string> events = new List<string>();
        float safeHours = Mathf.Max(1f, totalSeasonHours);

        if (frostEventOccurred)
            events.Add($"Lethal frost event (<= {activeCrop.FrostLethalTempC:F1}°C) caused total stand loss");

        if (droughtStressHours / safeHours >= 0.12f)
            events.Add($"Drought stress ({droughtStressHours:F0}h below {activeCrop.OptimalMoistureRange.x:F0}% moisture) reduced canopy vigor and grain/tuber fill");

        if (waterloggedStressHours / safeHours >= 0.12f)
            events.Add($"Waterlogging ({waterloggedStressHours:F0}h above {activeCrop.OptimalMoistureRange.y:F0}% moisture) restricted root oxygen and lowered quality");

        if (heatStressHours / safeHours >= 0.10f)
            events.Add($"Heat stress ({heatStressHours:F0}h above {activeCrop.HeatStressTempC:F0}°C) slowed development rate and caused surface blemishes");

        if (coldStressHours / safeHours >= 0.25f)
            events.Add($"Cool temperatures ({coldStressHours:F0}h below {activeCrop.OptimalTempRangeC.x:F0}°C) delayed GDD maturity progress");

        if (nitrogenDeficitHours / safeHours >= 0.15f)
            events.Add($"Nitrogen deficiency ({nitrogenDeficitHours:F0}h below threshold) slowed vegetative growth and capped yield potential");

        if (weedCompetitionHours / safeHours >= 0.15f)
            events.Add($"Weed competition ({weedCompetitionHours:F0}h >35% cover) drained soil water/N and slowed crop growth");

        if (highPestHours >= 6f)
            events.Add($"Sustained pest pressure ({highPestHours:F0}h >=45% risk) degraded market quality");

        if (events.Count == 0)
            events.Add("No major abiotic or biotic stress events; steady GDD development throughout cycle");

        List<string> soilWarnings = GetSoilConditionWarnings();
        for (int i = 0; i < soilWarnings.Count; i++)
            events.Add(soilWarnings[i]);

        return events;
    }

    public string GetOngoingSeasonStatusLine()
    {
        if (!HasActiveCrop)
            return $"{fieldName} ({SoilTypeName}): Fallow — Moisture {soilMoisturePercent:F0}%, N {nitrogenLevelKgHa:F0} kg/ha, Weeds {weedPressurePercent:F0}%";

        float estYield = CalculateFinalYield(out float estPct, out _);
        float estQual = CalculateCropQuality(out string estGrade, out _);
        List<string> activeStress = BuildSeasonStressExplanations();

        return $"{fieldName} ({SoilTypeName}): {activeCrop.CropName} [{GrowthStage}, {GrowthProgress:F0}%]\n" + $"   Projected: {estYield:F0} kg/ha ({estPct:F0}%) | Est. Quality: {estQual:F0}% [{estGrade}]\n" + $"   Inputs: {seasonIrrigationCount}x Water (+{seasonIrrigationAdded:F0}%), {seasonFertilizerCount}x Fertilizer (+{seasonNitrogenApplied:F0} N)\n" + $"   Soil Shift: ?N {(nitrogenLevelKgHa - startSeasonNitrogenKgHa):+0;-0;0} kg/ha, ?Moisture {(soilMoisturePercent - startSeasonMoisturePercent):+0;-0;0}%\n" + $"   Pests: {BuildPestDiseaseSummary()}\n" + $"   Stress Impact: {string.Join("; ", activeStress)}";
    }

    public float GetNutrientAvailabilityMultiplier()
    {
        Vector2 targetRange = HasActiveCrop ? activeCrop.OptimalPHRange : new Vector2(6.0f, 7.2f);

        if (pHValue >= targetRange.x && pHValue <= targetRange.y)
            return 1f;

        float deviation = pHValue < targetRange.x ? (targetRange.x - pHValue) : (pHValue - targetRange.y);
        return Mathf.Clamp(1f - (deviation * 0.32f), 0.30f, 1f);
    }

    public float GetCompactionRootGrowthMultiplier()
    {
        float threshold = HasActiveCrop ? activeCrop.MaxTolerableCompactionGCm3 : 1.55f;
        if (compactionGCm3 <= threshold)
            return 1f;

        float excess = compactionGCm3 - threshold;
        return Mathf.Clamp(1f - (excess * 1.8f), 0.40f, 1f);
    }

    public float GetSoilAerationPercent()
    {
        float densityPenalty = Mathf.Max(0f, compactionGCm3 - 1.0f) * 55f;
        float moisturePenalty = soilMoisturePercent * 0.45f;
        return Mathf.Clamp(100f - densityPenalty - moisturePenalty, 0f, 100f);
    }

    public List<string> GetSoilConditionWarnings()
    {
        List<string> warnings = new List<string>();
        float availability = GetNutrientAvailabilityMultiplier();
        Vector2 targetPH = HasActiveCrop ? activeCrop.OptimalPHRange : new Vector2(6.0f, 7.2f);

        if (availability < 0.95f)
        {
            string acidityLabel = pHValue < targetPH.x ? "Acidic" : "Alkaline";
            warnings.Add($"{acidityLabel} soil (pH {pHValue:F1}, optimal {targetPH.x:F1}–{targetPH.y:F1}) limiting nutrient availability ({availability * 100f:F0}%)");
        }

        float maxCompaction = HasActiveCrop ? activeCrop.MaxTolerableCompactionGCm3 : 1.55f;
        if (compactionGCm3 > maxCompaction)
        {
            warnings.Add($"High compaction ({compactionGCm3:F2} g/cm³ > {maxCompaction:F2}) restricting root growth & drainage (till with Spade between cycles)");
        }
        else if (compactionGCm3 > 1.45f)
        {
            warnings.Add($"Moderate compaction ({compactionGCm3:F2} g/cm³) slowing water infiltration");
        }

        float aeration = GetSoilAerationPercent();
        if (aeration < 25f)
        {
            warnings.Add($"Low root aeration ({aeration:F0}%) from compacted/wet soil");
        }

        return warnings;
    }

    private void OnEnable()
    {
        if (FieldManager.Instance != null)
            FieldManager.Instance.RegisterField(this);
    }

    private void OnDisable()
    {
        if (FieldManager.Instance != null)
            FieldManager.Instance.UnregisterField(this);
    }

    public void ChangeSoilType(SoilTypeSO newSoiltype)
    {
        soilType = newSoiltype;
        if (soilType == null)
            return;

        soilMoisturePercent = soilType.startingMoisturePercent;
        organicMatterPercent = soilType.startingOrganicMatterPercent;
        nitrogenLevelKgHa = soilType.startingNitrogenKgHa;
        phosphorusLevelKgHa = soilType.startingPhosphorusKgHa;
        potassiumLevelKgHa = soilType.startingPotassiumKgHa;
        pHValue = soilType.startingPH;

        if (soilType.unpreparedMaterial != null)
            unpreparedMaterial = soilType.unpreparedMaterial;
        if (soilType.preparedMaterial != null)
            preparedMaterial = soilType.preparedMaterial;

        UpdateGroundVisual();
    }
}
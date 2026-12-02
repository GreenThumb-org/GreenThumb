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
    [SerializeField] private float soilPH = 6.5f;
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
    [SerializeField] private float pHValue = 6.8f;
    [SerializeField] private float compactionGCm3 = 1.35f;

    [Header("Weed Management")]
    [Range(0f, 100f)][SerializeField] private float weedPressurePercent = 15f;
    [SerializeField] private int maxWeedPatches = 3;
    [SerializeField] private float weedRemovalDuration = 0.8f;
    [SerializeField] private GameObject weedPatchPrefab;

    [Header("Harvesting")]
    [SerializeField] private float harvestDuration = 1.5f;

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
    public float PHValue => pHValue;
    public float OrganicMatter => organicMatterPercent;
    public float Compaction => compactionGCm3;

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
    public float SoilPH => soilPH;
    public float OrganicMatterPercent => organicMatterPercent;
    public float NitrogenLevel => nitrogenLevelKgHa;
    public float PhosphorusLevel => phosphorusLevelKgHa;
    public float PotassiumLevel => potassiumLevelKgHa;
    public float Health => healthPercent;
    public float PestRisk => pestRiskPercent;

    public string TargetName => fieldName;
    public FieldData ParentField => this;
    public bool IsPrepared => isPrepared;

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
        pestRiskPercent = 0f;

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
        if (activeCrop != null)
        {
            cropHistory.Add(new CropHistoryRecord
            {
                crop = activeCrop,
                cropName = activeCrop.CropName,
                cropFamily = activeCrop.Family,
                seasonLabel = GetCurrentSeasonLabel(),
                wasHarvested = wasHarvested
            });

            if (cropHistory.Count > maxHistoryEntries)
                cropHistory.RemoveAt(0);

            if (wasHarvested && activeCrop.PostHarvestNitrogenCarryoverKgHa > 0f)
                nitrogenLevelKgHa += activeCrop.PostHarvestNitrogenCarryoverKgHa;
        }

        activeCrop = null;
        growthProgressPercent = 0f;
        overripeQualityPenalty = 0f;
        isPrepared = false;
        weedPressurePercent *= 0.25f;

        observationHistory.Clear();
        SyncWeedPatchVisuals();
        UpdateGroundVisual();

        if (spawnedCrop != null)
            Destroy(spawnedCrop.gameObject);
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

        if (equippedItem.ToolType == ToolType.HarvestTool && CanInteract(equippedItem))
            return harvestDuration;
        return 0f;
    }

    public void SimulateWeatherStep(WeatherDataPoint weather, float hoursElapsed = 1f)
    {
        if (weather == null)
            return;

        CropGrowthStage currentStage = HasActiveCrop ? activeCrop.GetCurrentStage(growthProgressPercent) : default;
        float waterMultiplier = HasActiveCrop ? currentStage.waterDemandMultiplier : 0f;
        float nitrogenMultiplier = HasActiveCrop ? currentStage.nitrogenDemandMultiplier : 0f;

        if (weather.temprature > 6f && soilMoisturePercent > 20f)
        {
            float tempFactor = Mathf.Clamp01((weather.temprature - 6f) / 18f);
            float moistureFactor = Mathf.Clamp01(soilMoisturePercent / 60f);
            float canopyShadingFactor = HasActiveCrop ? Mathf.Lerp(1f, 0.25f, growthProgressPercent / 100f) : 1.15f;
            float weedGrowthPerHour = 0.65f * tempFactor * moistureFactor * canopyShadingFactor;

            weedPressurePercent = Mathf.Clamp(weedPressurePercent + (weedGrowthPerHour * hoursElapsed), 0f, 100f);
        }

        SyncWeedPatchVisuals();

        float weedCompetitionRatio = weedPressurePercent / 100f;

        GetSoilHydrology(out float intakeFactor, out float fieldCapacity, out float drainageRatePerHour, out float evapMultiplier);

        float evaporation = Mathf.Max(0f, weather.temprature * 0.06f) * (1f - (weather.humidity / 100f)) * evapMultiplier * hoursElapsed;
        float cropWaterUse = HasActiveCrop ? activeCrop.WaterConsumptionPerHour * waterMultiplier * hoursElapsed : 0f;
        float weedWaterUse = weedCompetitionRatio * 0.25f * hoursElapsed;
        float rainfallGain = Mathf.Max(0f, weather.precipitation) * 1.5f * intakeFactor;

        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent + rainfallGain - evaporation - cropWaterUse - weedWaterUse, 0f, 100f);

        if (soilMoisturePercent > fieldCapacity)
        {
            float drained = Mathf.Min(soilMoisturePercent - fieldCapacity, drainageRatePerHour * hoursElapsed);
            soilMoisturePercent -= drained;
        }

        float weedNitrogenUse = weedCompetitionRatio * 0.20f * hoursElapsed;
        float cropNitrogenUse = HasActiveCrop ? activeCrop.NitrogenConsumptionPerHour * nitrogenMultiplier * hoursElapsed : 0f;
        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - cropNitrogenUse - weedNitrogenUse);

        if (!HasActiveCrop)
            return;

        EvaluateRotation(activeCrop, out float rotationNitrogenMult, out float rotationPestRiskPerHour, out _);

        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - (activeCrop.NitrogenConsumptionPerHour * nitrogenMultiplier * rotationNitrogenMult * hoursElapsed));

        float basePestChange = (weather.humidity > 75f && weather.temprature > 18f) ? 0.5f : -0.2f;
        pestRiskPercent = Mathf.Clamp(pestRiskPercent + ((basePestChange + rotationPestRiskPerHour) * hoursElapsed), 0f, 100f);

        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - (activeCrop.NitrogenConsumptionPerHour * nitrogenMultiplier * hoursElapsed));

        if (weather.humidity > 75f && weather.temprature > 18f)
            pestRiskPercent = Mathf.Clamp(pestRiskPercent + (0.5f * hoursElapsed), 0f, 100f);
        else
            pestRiskPercent = Mathf.Clamp(pestRiskPercent - (0.2f * hoursElapsed), 0f, 100f);

        ApplyStress(weather.temprature, hoursElapsed);

        float stressGrowthFactor = healthPercent <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, healthPercent / 100f);
        float weedGrowthPenalty = Mathf.Lerp(1f, 0.60f, weedCompetitionRatio);
        float gddEarned = Mathf.Max(0f, weather.temprature - activeCrop.BaseTempC) * (hoursElapsed / 24f);
        float growthStep = (gddEarned / activeCrop.RequiredGDD) * 100f * stressGrowthFactor * weedGrowthPenalty;
        growthProgressPercent = Mathf.Clamp(growthProgressPercent + growthStep, 0f, 150f);

        if (growthProgressPercent > activeCrop.MaxOptimalMaturityPercent && activeCrop.OverripeQualityLossPerHour > 0f)
            overripeQualityPenalty = Mathf.Clamp(overripeQualityPenalty + (activeCrop.OverripeQualityLossPerHour * hoursElapsed), 0f, 100f);

        UpdateCropVisualScale();
    }

    private void ApplyStress(float currentTempC, float hoursElapsed)
    {
        if (currentTempC <= activeCrop.FrostLethalTempC)
        {
            healthPercent = 0f;
            return;
        }

        bool isStressed = currentTempC > activeCrop.HeatStressTempC || soilMoisturePercent < activeCrop.OptimalMoistureRange.x || soilMoisturePercent > activeCrop.OptimalMoistureRange.y || nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.25f || weedPressurePercent > 70f;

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
            case ToolType.HarvestTool:
                return HasActiveCrop && IsInHarvestWindow;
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

        if (equippedItem.ToolType == ToolType.HarvestTool)
        {
            if (!HasActiveCrop)
                return $"No crop to harvest\n{inspectHint}";

            if (!IsInHarvestWindow)
                return $"Crop not ready to harvest ({growthProgressPercent:F0}%)\n{inspectHint}";

            return $"[Hold LMB] Harvest {activeCrop.CropName} ({HarvestWindowLabel})\n{inspectHint}";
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
        float addedMoisture = irrigationAmount * Mathf.Lerp(0.85f, 1.1f, intakeFactor);
        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent + addedMoisture, 0f, 100f);
        return true;
    }

    public bool TryFertilize()
    {
        if (nitrogenLevelKgHa >= maxNitrogenKgHa)
            return false;

        float nutrientRetention = soilType != null ? 1f - Mathf.Clamp01(soilType.soilNutrientLeachingFactor) : 1f;

        nitrogenLevelKgHa = Mathf.Min(maxNitrogenKgHa, nitrogenLevelKgHa + (nitrogenPerApplication * nutrientRetention));
        phosphorusMgKg += phosphorusPerApplication * nutrientRetention;
        potassiumMgKg += potassiumPerApplication * nutrientRetention;

        return true;
    }

    private bool CanFertilizeActiveCrop()
    {
        return activeCrop.nitrogenInputPerHour > 0f ||
               activeCrop.phosphorusInputPerHour > 0f ||
               activeCrop.potassiumInputPerHour > 0f;
    }
    private void GetSoilHydrology(out float intakeFactor, out float fieldCapacity, out float drainageRatePerHour, out float evapMultiplier)
    {
        if (soilType != null)
        {
            intakeFactor = soilType.waterIntakeFactor;
            fieldCapacity = soilType.fieldCapacityPercent;
            drainageRatePerHour = soilType.drainageRatePerHour;
            evapMultiplier = soilType.evaporationMultiplier;
            return;
        }

        intakeFactor = 0.85f;
        fieldCapacity = 65f;
        drainageRatePerHour = 2.5f;
        evapMultiplier = 1.00f;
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
        else if (context.EquippedItem.ToolType == ToolType.HarvestTool && CanInteract(context.EquippedItem))
            ClearField(true);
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
        soilPH = soilType.startingPH;
        organicMatterPercent = soilType.startingOrganicMatterPercent;
        nitrogenLevelKgHa = soilType.startingNitrogenKgHa;
        phosphorusLevelKgHa = soilType.startingPhosphorusKgHa;
        potassiumLevelKgHa = soilType.startingPotassiumKgHa;

        if (soilType.unpreparedMaterial != null)
            unpreparedMaterial = soilType.unpreparedMaterial;
        if (soilType.preparedMaterial != null)
            preparedMaterial = soilType.preparedMaterial;

        UpdateGroundVisual();
    }
}
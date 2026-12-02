using System.Collections.Generic;
using UnityEngine;
using System.Globalization;

public enum PlantingConditionStatus
{
    Suitable,
    Risky,
    Unsuitable
}

[RequireComponent(typeof(BoxCollider))]
public class FieldData : MonoBehaviour, IInteractable
{
    [Header("Field Identity")]
    [SerializeField] private string fieldName = "Field 01";

    [Header("Soil & Status")]
    [SerializeField] private float soilMoisturePercent = 45f;
    [SerializeField] private float nitrogenLevelKgHa = 120f;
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

    [Header("Soil Hydrology & Irrigation")]
    [SerializeField] private SoilTypeSO soilType;
    [SerializeField] private float irrigationDuration = 1.0f;
    [SerializeField] private float irrigationAmount = 20f;

    [Header("Soil Chemistry & Structure")]
    [SerializeField] private float phosphorusMgKg = 30f;
    [SerializeField] private float potassiumMgKg = 140f;
    [SerializeField] private float pHValue = 6.8f;
    [SerializeField] private float organicMatterPercent = 3.2f;
    [SerializeField] private float compactionGCm3 = 1.35f;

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
    public float NitrogenLevel => nitrogenLevelKgHa;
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
    }

    public bool TryPrepareField()
    {
        if (HasActiveCrop || isPrepared)
            return false;

        isPrepared = true;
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

        WeatherDataPoint weather = WeatherDataManager.Manager != null ? WeatherDataManager.Manager.CurrentDataPoint : null;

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
                    detailMessage = $"Season {currentName} outside sowing window ({startName}本endName})";
                    return PlantingConditionStatus.Unsuitable;
                }
            }

            if (weather.temprature < crop.MinPlantingTempC)
            {
                detailMessage = $"Soil/Air temp {weather.temprature:F1}ｰC below minimum {crop.MinPlantingTempC:F1}ｰC";
                return PlantingConditionStatus.Unsuitable;
            }
        }

        float minMoisture = crop.OptimalMoistureRange.x;
        float maxMoisture = crop.OptimalMoistureRange.y;

        if (soilMoisturePercent < minMoisture - 15f)
        {
            detailMessage = $"Moisture {soilMoisturePercent:F0}% too dry (Optimal {minMoisture:F0}本maxMoisture:F0}%)";
            return PlantingConditionStatus.Unsuitable;
        }

        if (soilMoisturePercent > maxMoisture + 15f)
        {
            detailMessage = $"Moisture {soilMoisturePercent:F0}% waterlogged (Optimal {minMoisture:F0}本maxMoisture:F0}%)";
            return PlantingConditionStatus.Unsuitable;
        }

        List<string> risks = new List<string>();

        if (weather != null && weather.temprature < crop.OptimalTempRangeC.x)
            risks.Add($"Cool temp {weather.temprature:F1}ｰC (Optimal {crop.OptimalTempRangeC.x:F0}本crop.OptimalTempRangeC.y:F0}ｰC)");

        if (soilMoisturePercent < minMoisture || soilMoisturePercent > maxMoisture)
            risks.Add($"Moisture {soilMoisturePercent:F0}% outside optimal {minMoisture:F0}本maxMoisture:F0}%");

        if (risks.Count > 0)
        {
            detailMessage = string.Join("; ", risks);
            return PlantingConditionStatus.Risky;
        }

        detailMessage = "Conditions suitable";
        return PlantingConditionStatus.Suitable;
    }

    public void ClearField()
    {
        activeCrop = null;
        growthProgressPercent = 0f;
        isPrepared = false;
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

        if (equippedItem.ToolType == ToolType.SeedPacket && CanInteract(equippedItem))
            return plantingDuration;

        return 0f;
    }

    public void SimulateWeatherStep(WeatherDataPoint weather, float hoursElapsed = 1f)
    {
        if (weather == null)
            return;

        CropGrowthStage currentStage = HasActiveCrop ? activeCrop.GetCurrentStage(growthProgressPercent) : default;
        float waterMultiplier = HasActiveCrop ? currentStage.waterDemandMultiplier : 0f;
        float nitrogenMultiplier = HasActiveCrop ? currentStage.nitrogenDemandMultiplier : 0f;

        GetSoilHydrology(out float intakeFactor, out float fieldCapacity, out float drainageRatePerHour, out float evapMultiplier);

        float evaporation = Mathf.Max(0f, weather.temprature * 0.06f) * (1f - (weather.humidity / 100f)) * evapMultiplier * hoursElapsed;
        float cropWaterUse = HasActiveCrop ? activeCrop.WaterConsumptionPerHour * waterMultiplier * hoursElapsed : 0f;
        float rainfallGain = Mathf.Max(0f, weather.precipitation) * 1.5f * intakeFactor;

        soilMoisturePercent = Mathf.Clamp(soilMoisturePercent + rainfallGain - evaporation - cropWaterUse, 0f, 100f);

        if (soilMoisturePercent > fieldCapacity)
        {
            float drained = Mathf.Min(soilMoisturePercent - fieldCapacity, drainageRatePerHour * hoursElapsed);
            soilMoisturePercent -= drained;
        }

        if (!HasActiveCrop)
            return;

        nitrogenLevelKgHa = Mathf.Max(0f, nitrogenLevelKgHa - (activeCrop.NitrogenConsumptionPerHour * nitrogenMultiplier * hoursElapsed));

        if (weather.humidity > 75f && weather.temprature > 18f)
            pestRiskPercent = Mathf.Clamp(pestRiskPercent + (0.5f * hoursElapsed), 0f, 100f);
        else
            pestRiskPercent = Mathf.Clamp(pestRiskPercent - (0.2f * hoursElapsed), 0f, 100f);

        ApplyStress(weather.temprature, hoursElapsed);

        float stressGrowthFactor = healthPercent <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, healthPercent / 100f);
        float gddEarned = Mathf.Max(0f, weather.temprature - activeCrop.BaseTempC) * (hoursElapsed / 24f);
        float growthStep = (gddEarned / activeCrop.RequiredGDD) * 100f * stressGrowthFactor;
        growthProgressPercent = Mathf.Clamp(growthProgressPercent + growthStep, 0f, 100f);

        UpdateCropVisualScale();
    }

    private void ApplyStress(float currentTempC, float hoursElapsed)
    {
        if (currentTempC <= activeCrop.FrostLethalTempC)
        {
            healthPercent = 0f;
            return;
        }

        bool isStressed = currentTempC > activeCrop.HeatStressTempC || soilMoisturePercent < activeCrop.OptimalMoistureRange.x || soilMoisturePercent > activeCrop.OptimalMoistureRange.y || nitrogenLevelKgHa < activeCrop.RequiredNitrogenKgHa * 0.25f;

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

        TestCropBillboard billboard = instance.GetComponentInChildren<TestCropBillboard>();
        if (billboard != null)
            billboard.Initialize(this);

        UpdateCropVisualScale();
    }

    private void UpdateCropVisualScale()
    {
        if (spawnedCrop == null)
            return;

        float scaleFactor = Mathf.Lerp(0.25f, 1f, growthProgressPercent / 100f);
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
            case ToolType.FertilizerSpreader:
            case ToolType.HandHoe:
                return true;
            case ToolType.SeedPacket:
                if (!isPrepared || HasActiveCrop || !equippedItem.IsSeed)
                    return false;
                return EvaluatePlantingConditions(equippedItem.AssociatedCrop, out _) != PlantingConditionStatus.Unsuitable;
            case ToolType.HarvestTool:
                return HasActiveCrop && growthProgressPercent >= 100f;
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

        if (equippedItem.ToolType == ToolType.SoilTester && SoilSamplingManager.Instance != null)
            return $"{SoilSamplingManager.Instance.GetFieldPrompt(this, PlayerInteraction.CurrentAimPoint)}\n{inspectHint}";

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
        else if (context.EquippedItem.ToolType == ToolType.SoilTester && SoilSamplingManager.Instance != null)
            SoilSamplingManager.Instance.HandleFieldSampleInteraction(this, context.HitPoint);
        else if (context.EquippedItem.ToolType == ToolType.SeedPacket && context.EquippedItem.IsSeed)
            TryPlantCrop(context.EquippedItem.AssociatedCrop);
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

    internal void ChangeSoilType(SoilTypeSO newSoiltype)
    {
        soilType = newSoiltype;
    }
}
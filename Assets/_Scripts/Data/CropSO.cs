using System;
using System.Collections.Generic;
using UnityEngine;

public enum CropFamily
{
    Cereal,
    Legume,
    RootTuber,
    Brassica,
    Other
}

[Serializable]
public struct CropGrowthStage
{
    public string stageName;
    [Range(0f, 100f)] public float minProgressPercent;
    public float waterDemandMultiplier;
    public float nitrogenDemandMultiplier;
}

[CreateAssetMenu(fileName = "NewCrop", menuName = "Greenthumb/Crop Data")]
public class CropSO : ScriptableObject
{
    [Header("Organic Matter")]
    [Min(0f)] public float organicMatterInputPerHour = 0.001f;
    [Min(0f)] public float fertilizerOrganicMatterInputPerHour = 0.005f;

    [Header("Identity & Visuals")]
    [SerializeField] private string cropName = "Wheat";
    [SerializeField] private GameObject cropPrefab;

    [Header("Planting & Soil Suitability")]
    [SerializeField] private SoilTypes preferredSoil = SoilTypes.ClayLoam;
    [Range(0.5f, 1.2f)][SerializeField] private float nonPreferredSoilYieldMultiplier = 0.90f;
    [SerializeField] private float minPlantingTempC = 5f;
    [SerializeField] private Vector2 optimalMoistureRange = new Vector2(40f, 65f);
    [SerializeField] private float requiredNitrogenKgHa = 120f;
    [Range(1, 12)][SerializeField] private int earliestPlantingMonth = 3;
    [Range(1, 12)][SerializeField] private int latestPlantingMonth = 10;

    [Header("Growth & GDD")]
    [SerializeField] private float baseTempC = 4f;
    [SerializeField] private float requiredGDD = 1500f;
    [SerializeField] private List<CropGrowthStage> growthStages = new List<CropGrowthStage>();

    [Header("Resource Consumption (Base / Hour)")]
    [SerializeField] private float waterConsumptionPerHour = 0.20f;
    [SerializeField] private float nitrogenConsumptionPerHour = 0.25f;
    [Min(0f)] public float phosphorusConsumptionPerHour;
    [Min(0f)] public float potassiumConsumptionPerHour;

    [Header("Nutrient Input (Fertilizer / Hour)")]
    [Min(0f)] public float nitrogenInputPerHour = 15f;
    [Min(0f)] public float phosphorusInputPerHour = 4f;
    [Min(0f)] public float potassiumInputPerHour = 8f;

    [Header("Stress Thresholds & Yield")]
    [SerializeField] private string climateType = "Temperate";
    [SerializeField] private Vector2 optimalTempRangeC = new Vector2(12f, 22f);
    [SerializeField] private float frostLethalTempC = -4f;
    [SerializeField] private float heatStressTempC = 30f;
    [SerializeField] private float stressHealthPenaltyPerHour = 1.5f;
    [SerializeField] private float baseYieldKgHa = 6500f;

    [Header("Crop Rotation & Carryover")]
    [SerializeField] private CropFamily cropFamily = CropFamily.Cereal;
    [Tooltip("Additional pest/disease risk per hour when this exact crop is repeated back-to-back")]
    [SerializeField] private float repeatSameCropPestRiskPerHour = 0.15f;
    [Tooltip("Additional pest/disease risk per hour when following a different crop of the same family")]
    [SerializeField] private float repeatSameFamilyPestRiskPerHour = 0.08f;
    [Tooltip("Multiplier on hourly nitrogen demand when repeated back-to-back (1.0 = no penalty)")]
    [SerializeField] private float repeatNitrogenDemandMultiplier = 1.10f;
    [Tooltip("Multiplier on hourly nitrogen demand when planted immediately after a Legume")]
    [SerializeField] private float afterLegumeNitrogenMultiplier = 0.85f;
    [Tooltip("Residual nitrogen (kg/ha) left in the soil when this crop is harvested")]
    [SerializeField] private float postHarvestNitrogenCarryoverKgHa = 0f;

    [Header("Growth, Maturity & Harvest Window")]
    [Tooltip("Growth % at which the crop visibly approaches maturity.")]
    [Range(50f, 99f)][SerializeField] private float approachingMaturityPercent = 85f;
    [SerializeField] private ToolType requiredHarvestTool = ToolType.Sickle;

    [Tooltip("Upper growth % bound of the optimal harvest window before overripening begins.")]
    [Range(100f, 150f)][SerializeField] private float maxOptimalMaturityPercent = 115f;

    [Tooltip("Quality % lost per hour once growth exceeds Max Optimal Maturity (0 = holds well in field).")]
    [Min(0f)][SerializeField] private float overripeQualityLossPerHour = 0.35f;

    [Header("Soil pH & Compaction Tolerance")]
    [SerializeField] private Vector2 optimalPHRange = new Vector2(6.0f, 7.2f);
    [Tooltip("Bulk density (g/cm³) above which root penetration and aeration become restricted.")]
    [Range(1.30f, 1.80f)][SerializeField] private float maxTolerableCompactionGCm3 = 1.55f;

    public Vector2 OptimalPHRange => optimalPHRange;
    public float MaxTolerableCompactionGCm3 => maxTolerableCompactionGCm3;

    public CropFamily Family => cropFamily;
    public float RepeatSameCropPestRiskPerHour => repeatSameCropPestRiskPerHour;
    public float RepeatSameFamilyPestRiskPerHour => repeatSameFamilyPestRiskPerHour;
    public float RepeatNitrogenDemandMultiplier => repeatNitrogenDemandMultiplier;
    public float AfterLegumeNitrogenMultiplier => afterLegumeNitrogenMultiplier;
    public float PostHarvestNitrogenCarryoverKgHa => postHarvestNitrogenCarryoverKgHa;

    [TextArea(2, 4)]
    [SerializeField] private string growingRequirements;

    public string CropName => cropName;
    public GameObject CropPrefab => cropPrefab;
    public SoilTypes PreferredSoil => preferredSoil;
    public float MinPlantingTempC => minPlantingTempC;
    public Vector2 OptimalMoistureRange => optimalMoistureRange;
    public float RequiredNitrogenKgHa => requiredNitrogenKgHa;
    public int EarliestPlantingMonth => earliestPlantingMonth;
    public int LatestPlantingMonth => latestPlantingMonth;
    public ToolType RequiredHarvestTool => requiredHarvestTool;
    public float BaseTempC => baseTempC;
    public float RequiredGDD => requiredGDD;
    public IReadOnlyList<CropGrowthStage> GrowthStages => growthStages;
    public float WaterConsumptionPerHour => waterConsumptionPerHour;
    public float NitrogenConsumptionPerHour => nitrogenConsumptionPerHour;
    public string ClimateType => climateType;
    public Vector2 OptimalTempRangeC => optimalTempRangeC;
    public float FrostLethalTempC => frostLethalTempC;
    public float HeatStressTempC => heatStressTempC;
    public float StressHealthPenaltyPerHour => stressHealthPenaltyPerHour;
    public float BaseYieldKgHa => baseYieldKgHa;
    public float NonPreferredSoilYieldMultiplier => nonPreferredSoilYieldMultiplier;

    public float ApproachingMaturityPercent => approachingMaturityPercent;
    public float MaxOptimalMaturityPercent => maxOptimalMaturityPercent;
    public float OverripeQualityLossPerHour => overripeQualityLossPerHour;

    public CropGrowthStage GetCurrentStage(float progressPercent)
    {
        if (growthStages == null || growthStages.Count == 0)
            return new CropGrowthStage { stageName = progressPercent >= 100f ? "Mature" : "Growing", waterDemandMultiplier = 1f, nitrogenDemandMultiplier = 1f };

        CropGrowthStage currentStage = growthStages[0];
        for (int i = 0; i < growthStages.Count; i++)
            if (progressPercent >= growthStages[i].minProgressPercent)
                currentStage = growthStages[i];

        return currentStage;
    }

    public string GetStageName(float progressPercent)
    {
        return GetCurrentStage(progressPercent).stageName;
    }

    public string GetFormattedRequirements()
    {
        return $"Climate: {climateType} ({optimalTempRangeC.x:F0}–{optimalTempRangeC.y:F0} °C, Min Sow: {minPlantingTempC:F0} °C)\n" + $"Soil: {preferredSoil} | Moisture: {optimalMoistureRange.x:F0}–{optimalMoistureRange.y:F0}% | Min N: {requiredNitrogenKgHa:F0} kg/ha\n" + $"Maturity: {requiredGDD:F0} GDD | Est. Yield: {baseYieldKgHa:F0} kg/ha\n" + $"Notes: {growingRequirements}";
    }
}
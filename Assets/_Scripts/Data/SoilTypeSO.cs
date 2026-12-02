using UnityEngine;

[CreateAssetMenu(fileName = "NewSoilType", menuName = "Greenthumb/Soil Type")]
public class SoilTypeSO : ScriptableObject
{
    [Header("Identity")]
    public string soilName = "Loam";
    public SoilTypes soilType = SoilTypes.Loam;

    [Header("Hydrology (Retention, Intake & Drainage)")]
    [Range(0f, 1f)] public float waterIntakeFactor = 0.85f;
    public float waterIntakeThreshold = 45f;
    [Range(0f, 1f)] public float waterLossFactor = 0.55f;
    [Range(0f, 100f)] public float fieldCapacityPercent = 65f;
    public float drainageRatePerHour = 2.5f;
    public float evaporationMultiplier = 1.0f;

    [Header("Nutrients & Organic Matter")]
    public float soilOrganicMatterFactor = 1.0f;
    public float soilNutrientLeachingFactor = 0.4f;
    public float organicMatterDecompositionRate = 0.0015f;

    [Header("Compaction")]
    public float pressureFactor = 0.02f;
    public float compactionRegenerationRate = 0.0002f;

    [Header("Visuals")]
    public Material unpreparedMaterial;
    public Material preparedMaterial;

    [Header("Starting Values")]
    [Range(3.5f, 9.5f)] public float startingPH = 6.5f;
    [Range(0f, 15f)] public float startingOrganicMatterPercent = 3.0f;
    [Range(0f, 100f)] public float startingMoisturePercent = 45f;
    [Min(0f)] public float startingNitrogenKgHa = 120f;
    [Min(0f)] public float startingPhosphorusKgHa = 45f;
    [Min(0f)] public float startingPotassiumKgHa = 150f;
}
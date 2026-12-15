#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SoilTypeAssetGenerator
{
    private const string OutputFolder = "Assets/Resources/SoilTypes";

    [MenuItem("Greenthumb/Generate Soil Type Assets")]
    public static void GenerateAllSoilAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "SoilTypes");

        CreateOrUpdateSoil(
            fileName: "Sand",
            soilName: "Sand",
            type: SoilTypes.Sand,
            intakeFactor: 0.95f,
            intakeThreshold: 25f,
            lossFactor: 0.90f,
            fieldCapacity: 35f,
            drainageRate: 8.0f,
            evapMult: 1.35f,
            omFactor: 0.75f,
            leachingFactor: 0.80f,
            omDecompRate: 0.0010f,
            pressureFactor: 0.010f,
            compactionRegen: 0.00010f
        );

        CreateOrUpdateSoil(
            fileName: "SandyLoam",
            soilName: "Sandy Loam",
            type: SoilTypes.SandyLoam,
            intakeFactor: 0.90f,
            intakeThreshold: 35f,
            lossFactor: 0.75f,
            fieldCapacity: 50f,
            drainageRate: 4.5f,
            evapMult: 1.15f,
            omFactor: 0.90f,
            leachingFactor: 0.60f,
            omDecompRate: 0.0012f,
            pressureFactor: 0.015f,
            compactionRegen: 0.00015f
        );

        CreateOrUpdateSoil(
            fileName: "Loam",
            soilName: "Loam",
            type: SoilTypes.Loam,
            intakeFactor: 0.85f,
            intakeThreshold: 45f,
            lossFactor: 0.55f,
            fieldCapacity: 65f,
            drainageRate: 2.5f,
            evapMult: 1.00f,
            omFactor: 1.00f,
            leachingFactor: 0.40f,
            omDecompRate: 0.0015f,
            pressureFactor: 0.020f,
            compactionRegen: 0.00020f
        );

        CreateOrUpdateSoil(
            fileName: "ClayLoam",
            soilName: "Clay Loam",
            type: SoilTypes.ClayLoam,
            intakeFactor: 0.75f,
            intakeThreshold: 55f,
            lossFactor: 0.40f,
            fieldCapacity: 75f,
            drainageRate: 1.2f,
            evapMult: 0.85f,
            omFactor: 0.90f,
            leachingFactor: 0.30f,
            omDecompRate: 0.0011f,
            pressureFactor: 0.030f,
            compactionRegen: 0.00015f
        );

        CreateOrUpdateSoil(
            fileName: "Clay",
            soilName: "Clay",
            type: SoilTypes.Clay,
            intakeFactor: 0.65f,
            intakeThreshold: 65f,
            lossFactor: 0.30f,
            fieldCapacity: 85f,
            drainageRate: 0.5f,
            evapMult: 0.75f,
            omFactor: 0.80f,
            leachingFactor: 0.20f,
            omDecompRate: 0.0008f,
            pressureFactor: 0.040f,
            compactionRegen: 0.00010f
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated all 5 SoilTypeSO assets in " + OutputFolder);
    }

    private static void CreateOrUpdateSoil(
        string fileName,
        string soilName,
        SoilTypes type,
        float intakeFactor,
        float intakeThreshold,
        float lossFactor,
        float fieldCapacity,
        float drainageRate,
        float evapMult,
        float omFactor,
        float leachingFactor,
        float omDecompRate,
        float pressureFactor,
        float compactionRegen)
    {
        string assetPath = Path.Combine(OutputFolder, fileName + ".asset");
        SoilTypeSO asset = AssetDatabase.LoadAssetAtPath<SoilTypeSO>(assetPath);

        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<SoilTypeSO>();
            AssetDatabase.CreateAsset(asset, assetPath);
        }

        asset.soilName = soilName;
        asset.soilType = type;
        asset.waterIntakeFactor = intakeFactor;
        asset.waterIntakeThreshold = intakeThreshold;
        asset.waterLossFactor = lossFactor;
        asset.fieldCapacityPercent = fieldCapacity;
        asset.drainageRatePerHour = drainageRate;
        asset.evaporationMultiplier = evapMult;
        asset.soilOrganicMatterFactor = omFactor;
        asset.soilNutrientLeachingFactor = leachingFactor;
        asset.organicMatterDecompositionRate = omDecompRate;
        asset.pressureFactor = pressureFactor;
        asset.compactionRegenerationRate = compactionRegen;

        EditorUtility.SetDirty(asset);
    }
}
#endif
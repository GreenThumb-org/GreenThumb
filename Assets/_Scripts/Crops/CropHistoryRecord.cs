using System;
using System.Collections.Generic;

[Serializable]
public class CropHistoryRecord
{
    public string fieldName;
    public int yearNumber;
    public CropSO crop;
    public string cropName;
    public CropFamily cropFamily;
    public string seasonLabel;
    public string harvestTimingLabel;
    public bool wasHarvested;

    // Yield & Quality
    public float finalYieldKgHa;
    public float yieldPotentialPercent;
    public float qualityScorePercent;
    public string qualityGrade;

    // Water & Fertilizer Use
    public int irrigationCount;
    public float totalIrrigationAddedPercent;
    public int fertilizerCount;
    public float totalNitrogenAppliedKgHa;
    public float totalPhosphorusAppliedMgKg;
    public float totalPotassiumAppliedMgKg;

    // Soil Changes
    public float nitrogenDeltaKgHa;
    public float phosphorusDeltaMgKg;
    public float potassiumDeltaMgKg;
    public float moistureDeltaPercent;

    // Pest, Disease & Stress Explanations
    public float peakPestRiskPercent;
    public string pestDiseaseSummary;
    public List<string> mainYieldFactors = new List<string>();
    public List<string> qualityFactors = new List<string>();
    public List<string> stressEvents = new List<string>();
}
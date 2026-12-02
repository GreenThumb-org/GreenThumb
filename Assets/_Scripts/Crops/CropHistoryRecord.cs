using System;
using System.Collections.Generic;

[Serializable]
public class CropHistoryRecord
{
    public CropSO crop;
    public string cropName;
    public CropFamily cropFamily;
    public string seasonLabel;
    public string harvestTimingLabel;
    public bool wasHarvested;
    public float finalYieldKgHa;
    public float yieldPotentialPercent;
    public float qualityScorePercent;
    public string qualityGrade;
    public List<string> mainYieldFactors = new List<string>();
    public List<string> qualityFactors = new List<string>();
}
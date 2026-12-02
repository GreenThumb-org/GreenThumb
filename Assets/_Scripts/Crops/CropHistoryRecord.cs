using System;
using System.Collections.Generic;

[Serializable]
public class CropHistoryRecord
{
    public CropSO crop;
    public string cropName;
    public CropFamily cropFamily;
    public string seasonLabel;
    public bool wasHarvested;
    public float finalYieldKgHa;
    public float yieldPotentialPercent;
    public List<string> mainYieldFactors = new List<string>();
}
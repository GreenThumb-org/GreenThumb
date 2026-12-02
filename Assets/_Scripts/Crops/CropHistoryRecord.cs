using System;

[Serializable]
public class CropHistoryRecord
{
    public CropSO crop;
    public string cropName;
    public CropFamily cropFamily;
    public string seasonLabel;
    public bool wasHarvested;
}
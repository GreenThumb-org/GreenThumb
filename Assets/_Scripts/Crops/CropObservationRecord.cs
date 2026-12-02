using System;
using System.Collections.Generic;

[Serializable]
public class CropObservationRecord
{
    public string timestamp;
    public string cropName;
    public string growthStage;
    public float growthProgressPercent;
    public float canopyVigorPercent;
    public int pestCountPerTenLeaves;
    public string pestObservation;
    public float weedPressurePercent;
    public string weedObservation;
    public List<string> observedSymptoms = new List<string>();
}
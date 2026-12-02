using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRegion", menuName = "Greenthumb/Region")]
public class RegionSO : ScriptableObject
{
    [Header("Region Identity")]
    public string regionName = "Default Region";
    public string weatherDataFileName;

    [TextArea(2, 4)]
    public string regionDescription;

    [Header("Field Soil Profiles (4 Fields)")]
    public List<SoilTypeSO> soilProfiles = new List<SoilTypeSO>();
}

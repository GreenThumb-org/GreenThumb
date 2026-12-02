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

public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance { get; private set; }

    [Header("Active Region")]
    [SerializeField] private RegionSO activeRegion;

    public RegionSO ActiveRegion => activeRegion;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        ApplyRegionToFields();
    }

    public void SetRegion(RegionSO newRegion, bool applyImmediately = true)
    {
        activeRegion = newRegion;
        if (applyImmediately)
            ApplyRegionToFields();
    }

    [ContextMenu("Apply Region To Fields")]
    public void ApplyRegionToFields()
    {
        if (activeRegion == null || activeRegion.soilProfiles == null || activeRegion.soilProfiles.Count == 0)
            return;

        if (FieldManager.Instance == null)
        {
            Debug.LogWarning("RegionManager: FieldManager.Instance is null; cannot apply region soil profiles.");
            return;
        }

        IReadOnlyList<FieldData> fields = FieldManager.Instance.Fields;
        int profileCount = activeRegion.soilProfiles.Count;

        for (int i = 0; i < fields.Count; i++)
        {
            FieldData field = fields[i];
            if (field == null)
                continue;

            SoilTypeSO profile = activeRegion.soilProfiles[i % profileCount];
            if (profile != null)
                field.ChangeSoilType(profile);
        }
    }
}

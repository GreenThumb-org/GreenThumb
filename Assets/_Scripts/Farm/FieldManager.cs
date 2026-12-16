using System.Collections.Generic;
using UnityEngine;

public class FieldManager : MonoBehaviour
{
    public static FieldManager Instance { get; private set; }

    private readonly List<FieldData> fields = new List<FieldData>();

    [SerializeField] private RegionSO currentRegion;

    public IReadOnlyList<FieldData> Fields => fields;
    public RegionSO CurrentRegion => currentRegion;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        FieldData[] existingFields = FindObjectsByType<FieldData>(FindObjectsSortMode.None);
        System.Array.Sort(existingFields, (a, b) => string.CompareOrdinal(a.FieldName, b.FieldName));

        for (int i = 0; i < existingFields.Length; i++)
            RegisterField(existingFields[i]);
    }

    public void RegisterField(FieldData field)
    {
        if (field == null || fields.Contains(field))
            return;

        fields.Add(field);
        ApplySoilProfileToField(field, fields.Count - 1);
    }

    public void InitializeNewFarm(RegionSO newRegion = null)
    {
        if (newRegion != null)
            currentRegion = newRegion;

        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] == null)
                continue;

            fields[i].ClearField(wasHarvested: false);
            ApplySoilProfileToField(fields[i], i);
        }
    }

    [ContextMenu("Apply Region To Fields")]
    public void ApplyRegionToFields()
    {
        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] != null)
                ApplySoilProfileToField(fields[i], i);
        }
    }

    private void ApplySoilProfileToField(FieldData field, int fieldIndex)
    {
        if (currentRegion == null || currentRegion.soilProfiles == null || currentRegion.soilProfiles.Count == 0)
            return;

        SoilTypeSO profile = currentRegion.soilProfiles[fieldIndex % currentRegion.soilProfiles.Count];
        if (profile != null)
            field.ChangeSoilType(profile);
    }

    public bool HasAnyActiveCrops()
    {
        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] != null && fields[i].HasActiveCrop)
                return true;
        }

        return false;
    }

    public void PrepareFieldsForNewSpring()
    {
        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] != null)
                fields[i].ApplyWinterOffSeasonTransition();
        }
    }

    public void UnregisterField(FieldData field)
    {
        if (field != null)
            fields.Remove(field);
    }

    public void SimulateAllFields(WeatherDataPoint weather, float hoursElapsed)
    {
        for (int i = 0; i < fields.Count; i++)
            if (fields[i] != null)
                fields[i].SimulateWeatherStep(weather, hoursElapsed);
    }
}
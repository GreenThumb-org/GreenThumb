using System.Collections.Generic;
using UnityEngine;

public class SoilSamplingManager : MonoBehaviour
{
    public static SoilSamplingManager Instance { get; private set; }

    [Header("Sampling Workflow Settings")]
    [SerializeField] private int requiredSubsamples = 3;
    [SerializeField] private float minSubsampleDistance = 1.5f;
    [SerializeField] private float subsampleCollectDuration = 0.75f;
    [SerializeField] private float kitAnalysisDuration = 1.5f;

    [Header("Optional Visuals & UI")]
    [SerializeField] private GameObject subsampleMarkerPrefab;
    private SoilTestResultsUI resultsUI;

    private FieldData sampledField;
    private readonly List<Vector3> sampleLocations = new List<Vector3>();
    private readonly List<GameObject> spawnedMarkers = new List<GameObject>();

    public FieldData SampledField => sampledField;
    public int CollectedCount => sampleLocations.Count;
    public int RequiredCount => requiredSubsamples;
    public bool HasCompleteCompositeSample => sampledField != null && sampleLocations.Count >= requiredSubsamples;

    private const string ResourcesFolderName = "SoilTypes";
    internal List<SoilTypeSO> soilTypes = new List<SoilTypeSO>();
    [SerializeField] private List<SoilTypeSO> excludedSoilTypes = new List<SoilTypeSO>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        LoadDataFromResources();
    }

    private void LoadDataFromResources()
    {
        SoilTypeSO[] loadedData = Resources.LoadAll<SoilTypeSO>(ResourcesFolderName);

        foreach (SoilTypeSO item in loadedData)
        {
            if (excludedSoilTypes.Contains(item))
                continue;

            soilTypes.Add(item);
        }
    }

    public bool IsReadyToAnalyzeField(FieldData field)
    {
        return field != null && sampledField == field && sampleLocations.Count >= requiredSubsamples;
    }

    public bool CanInteractWithField(FieldData field, Vector3 aimPoint)
    {
        if (field == null)
            return false;

        if (IsReadyToAnalyzeField(field))
            return true;

        if (sampledField != field)
            return true;

        return !IsTooCloseToExistingSample(aimPoint);
    }

    public float GetInteractionDuration(FieldData field, Vector3 aimPoint)
    {
        if (!CanInteractWithField(field, aimPoint))
            return 0f;

        return IsReadyToAnalyzeField(field) ? kitAnalysisDuration : subsampleCollectDuration;
    }

    public string GetFieldPrompt(FieldData field, Vector3 aimPoint)
    {
        if (field == null)
            return string.Empty;

        if (IsReadyToAnalyzeField(field))
            return $"[Hold LMB] Run Test Kit Analysis ({field.FieldName})";

        if (sampledField != null && sampledField != field && sampleLocations.Count > 0)
            return $"[Hold LMB] Collect Subsample (0/{requiredSubsamples}) - Discards {sampledField.FieldName} sample";

        if (sampledField == field && IsTooCloseToExistingSample(aimPoint))
            return $"Move to a new spot on {field.FieldName} ({sampleLocations.Count}/{requiredSubsamples})";

        int current = sampledField == field ? sampleLocations.Count : 0;
        return $"[Hold LMB] Collect Soil Subsample ({current}/{requiredSubsamples})";
    }

    public void HandleFieldSampleInteraction(FieldData field, Vector3 hitPoint)
    {
        if (field == null)
            return;

        if (IsReadyToAnalyzeField(field))
        {
            CompleteAnalysis(field);
            return;
        }

        if (sampledField != field)
            ClearCurrentSample();

        if (IsTooCloseToExistingSample(hitPoint))
            return;

        sampledField = field;
        sampleLocations.Add(hitPoint);

        if (subsampleMarkerPrefab != null)
        {
            GameObject marker = Instantiate(subsampleMarkerPrefab, hitPoint, Quaternion.identity);
            spawnedMarkers.Add(marker);
        }
    }

    public void CompleteAnalysis(FieldData targetField)
    {
        if (targetField == null)
            return;

        if (resultsUI != null)
            resultsUI.ShowReport(targetField);

        ClearCurrentSample();
    }

    public void ClearCurrentSample()
    {
        sampledField = null;
        sampleLocations.Clear();

        for (int i = 0; i < spawnedMarkers.Count; i++)
            if (spawnedMarkers[i] != null)
                Destroy(spawnedMarkers[i]);

        spawnedMarkers.Clear();
    }

    private bool IsTooCloseToExistingSample(Vector3 point)
    {
        float minSqrDist = minSubsampleDistance * minSubsampleDistance;

        for (int i = 0; i < sampleLocations.Count; i++)
            if ((sampleLocations[i] - point).sqrMagnitude < minSqrDist)
                return true;

        return false;
    }

    internal void SetUI(SoilTestResultsUI ui)
    {
        resultsUI = ui;
    }

    public SoilTypeSO GetSoilTypeSO(SoilTypes targetSoilType)
    {
        if (soilTypes.Count == 0)
            LoadDataFromResources();

        for (int i = 0; i < soilTypes.Count; i++)
        {
            if (soilTypes[i] != null && soilTypes[i].soilType == targetSoilType)
                return soilTypes[i];
        }

        return null;
    }
}
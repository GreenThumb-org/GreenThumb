using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class SeasonSummaryReport
{
    public int year;
    public FarmSeason season;
    public string title;
    public string formattedReport;
}

public class SeasonSummaryManager : MonoBehaviour
{
    public static SeasonSummaryManager Instance { get; private set; }
    public static event Action<SeasonSummaryReport> OnSeasonSummarized;

    [Header("Settings")]
    [SerializeField] private bool autoOpenReviewInWinter = true;
    [SerializeField] private int maxStoredReports = 12;

    private readonly List<SeasonSummaryReport> reports = new List<SeasonSummaryReport>();
    private FarmSeason lastObservedSeason = FarmSeason.Spring;
    private int lastObservedYear = 1;
    private bool hasPlantedInCurrentYear;
    private bool initialized;

    public IReadOnlyList<SeasonSummaryReport> Reports => reports;
    public SeasonSummaryReport LatestReport => reports.Count > 0 ? reports[reports.Count - 1] : null;

    public bool AreAllCropsHarvested =>
        hasPlantedInCurrentYear &&
        FieldManager.Instance != null &&
        !FieldManager.Instance.HasAnyActiveCrops();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        TimeManager.OnTimeAdvanced += HandleTimeAdvanced;
    }

    private void OnDisable()
    {
        TimeManager.OnTimeAdvanced -= HandleTimeAdvanced;
    }

    private void Update()
    {
        if (!hasPlantedInCurrentYear && FieldManager.Instance != null && FieldManager.Instance.HasAnyActiveCrops())
            hasPlantedInCurrentYear = true;
    }

    private void HandleTimeAdvanced()
    {
        TimeManager tm = TimeManager.Instance;
        if (tm == null)
            return;

        if (!initialized)
        {
            lastObservedSeason = tm.CurrentSeason;
            lastObservedYear = tm.CurrentYear;
            initialized = true;
            return;
        }

        if (tm.CurrentYear != lastObservedYear)
        {
            lastObservedYear = tm.CurrentYear;
            hasPlantedInCurrentYear = FieldManager.Instance != null && FieldManager.Instance.HasAnyActiveCrops();
        }

        if (tm.CurrentSeason != lastObservedSeason)
        {
            FarmSeason previousSeason = lastObservedSeason;
            lastObservedSeason = tm.CurrentSeason;

            if (tm.CurrentSeason == FarmSeason.Winter && previousSeason != FarmSeason.Winter)
            {
                SeasonSummaryReport annualReport = GenerateAnnualReport(tm.CurrentYear, isLivePreview: false);
                StoreReport(annualReport);
                OnSeasonSummarized?.Invoke(annualReport);

                if (autoOpenReviewInWinter)
                {
                    SeasonReviewUI ui = FindFirstObjectByType<SeasonReviewUI>(FindObjectsInactive.Include);
                    if (ui != null)
                        ui.OpenLatestReport();
                }
            }
        }
    }

    private void StoreReport(SeasonSummaryReport report)
    {
        for (int i = reports.Count - 1; i >= 0; i--)
        {
            if (reports[i].year == report.year)
            {
                reports[i] = report;
                return;
            }
        }

        reports.Add(report);
        if (reports.Count > maxStoredReports)
            reports.RemoveAt(0);
    }

    public SeasonSummaryReport GenerateLivePreviewReport()
    {
        TimeManager tm = TimeManager.Instance;
        int year = tm != null ? tm.CurrentYear : 1;
        bool isComplete = tm != null && tm.IsOffSeason;
        return GenerateAnnualReport(year, isLivePreview: !isComplete);
    }

    private SeasonSummaryReport GenerateAnnualReport(int year, bool isLivePreview)
    {
        StringBuilder sb = new StringBuilder();
        string headerSuffix = isLivePreview ? "Growing Season (In Progress)" : "End-of-Season Report";

        IReadOnlyList<FieldData> fields = FieldManager.Instance != null ? FieldManager.Instance.Fields : null;
        if (fields == null || fields.Count == 0)
        {
            return new SeasonSummaryReport
            {
                year = year,
                season = FarmSeason.Winter,
                title = $"Year {year} — {headerSuffix}",
                formattedReport = "No fields registered."
            };
        }

        int totalHarvests = 0;
        float farmTotalYieldKgHa = 0f;
        int farmIrrigations = 0;
        int farmFertilizations = 0;
        float farmNitrogenApplied = 0f;

        sb.AppendLine("=== HARVESTED CROPS & QUALITY ===");

        for (int i = 0; i < fields.Count; i++)
        {
            FieldData field = fields[i];
            if (field == null || field.CropHistory == null)
                continue;

            for (int h = 0; h < field.CropHistory.Count; h++)
            {
                CropHistoryRecord rec = field.CropHistory[h];
                if (rec.yearNumber != year)
                    continue;

                if (rec.wasHarvested)
                {
                    totalHarvests++;
                    farmTotalYieldKgHa += rec.finalYieldKgHa;
                    farmIrrigations += rec.irrigationCount;
                    farmFertilizations += rec.fertilizerCount;
                    farmNitrogenApplied += rec.totalNitrogenAppliedKgHa;

                    sb.AppendLine($"• {field.FieldName} ({field.SoilTypeName}) — {rec.cropName} [{rec.seasonLabel}]");
                    sb.AppendLine($"   Yield: {rec.finalYieldKgHa:F0} kg/ha ({rec.yieldPotentialPercent:F0}% of potential) | Quality: {rec.qualityScorePercent:F0}% [{rec.qualityGrade}]");
                    sb.AppendLine($"   Water & Fertilizer: {rec.irrigationCount}x irrigated (+{rec.totalIrrigationAddedPercent:F0}% moisture), {rec.fertilizerCount}x fertilized (+{rec.totalNitrogenAppliedKgHa:F0} kg/ha N, +{rec.totalPhosphorusAppliedMgKg:F0} P, +{rec.totalPotassiumAppliedMgKg:F0} K)");
                    sb.AppendLine($"   Soil Changes: ΔN {rec.nitrogenDeltaKgHa:+0;-0;0} kg/ha | ΔP {rec.phosphorusDeltaMgKg:+0;-0;0} | ΔK {rec.potassiumDeltaMgKg:+0;-0;0} | ΔMoisture {rec.moistureDeltaPercent:+0;-0;0}%");
                    sb.AppendLine($"   Pest & Disease: {rec.pestDiseaseSummary}");
                    sb.AppendLine($"   Yield Drivers: {string.Join("; ", rec.mainYieldFactors)}");
                    sb.AppendLine($"   Quality Drivers: {string.Join("; ", rec.qualityFactors)}");
                    sb.AppendLine($"   Stress Events & Impact: {string.Join("; ", rec.stressEvents)}");
                }
                else
                {
                    sb.AppendLine($"• {field.FieldName} — {rec.cropName} (Ended unharvested: {string.Join("; ", rec.stressEvents)})");
                }
            }
        }

        if (totalHarvests == 0)
            sb.AppendLine("• No crops harvested during this growing year.");

        sb.AppendLine();
        sb.AppendLine("=== CURRENT FIELD & SOIL CARRYOVER STATE ===");

        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] != null)
                sb.AppendLine("• " + fields[i].GetOngoingSeasonStatusLine());
        }

        sb.AppendLine();
        sb.AppendLine("=== FARM-WIDE TOTALS (NON-FINANCIAL) ===");
        sb.AppendLine($"• Harvested Plots: {totalHarvests} | Combined Harvested Yield: {farmTotalYieldKgHa:F0} kg/ha");
        sb.AppendLine($"• Season Inputs: {farmIrrigations} irrigations | {farmFertilizations} fertilizer applications ({farmNitrogenApplied:F0} kg/ha N applied)");

        if (!isLivePreview)
        {
            sb.AppendLine();
            sb.AppendLine("Off-Season Ready: Soil conditions and crop rotation history are preserved. Click 'Start Next Spring' (or press Enter) when ready.");
        }

        return new SeasonSummaryReport
        {
            year = year,
            season = FarmSeason.Winter,
            title = $"Year {year} — {headerSuffix}",
            formattedReport = sb.ToString()
        };
    }
}
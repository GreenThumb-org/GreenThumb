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
    private bool initialized;

    public IReadOnlyList<SeasonSummaryReport> Reports => reports;
    public SeasonSummaryReport LatestReport => reports.Count > 0 ? reports[reports.Count - 1] : null;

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

        if (tm.CurrentSeason != lastObservedSeason || tm.CurrentYear != lastObservedYear)
        {
            SeasonSummaryReport report = GenerateReportForSeason(lastObservedYear, lastObservedSeason);
            reports.Add(report);
            if (reports.Count > maxStoredReports)
                reports.RemoveAt(0);

            lastObservedSeason = tm.CurrentSeason;
            lastObservedYear = tm.CurrentYear;

            OnSeasonSummarized?.Invoke(report);

            if (autoOpenReviewInWinter && tm.CurrentSeason == FarmSeason.Winter)
            {
                SeasonReviewUI ui = FindFirstObjectByType<SeasonReviewUI>(FindObjectsInactive.Include);
                if (ui != null)
                    ui.OpenLatestReport();
            }
        }
    }

    public SeasonSummaryReport GenerateLivePreviewReport()
    {
        TimeManager tm = TimeManager.Instance;
        int year = tm != null ? tm.CurrentYear : 1;
        FarmSeason season = tm != null ? tm.CurrentSeason : FarmSeason.Spring;
        return GenerateReportForSeason(year, season, isLivePreview: true);
    }

    private SeasonSummaryReport GenerateReportForSeason(int year, FarmSeason season, bool isLivePreview = false)
    {
        StringBuilder sb = new StringBuilder();
        string seasonPrefix = season.ToString();
        string headerSuffix = isLivePreview ? " (In Progress)" : " Summary";

        IReadOnlyList<FieldData> fields = FieldManager.Instance != null ? FieldManager.Instance.Fields : null;
        if (fields == null || fields.Count == 0)
        {
            return new SeasonSummaryReport
            {
                year = year,
                season = season,
                title = $"Year {year} — {season}{headerSuffix}",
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
                bool matchesPeriod = rec.yearNumber == year &&
                    (isLivePreview || (!string.IsNullOrEmpty(rec.seasonLabel) && rec.seasonLabel.StartsWith(seasonPrefix)));

                if (!matchesPeriod)
                    continue;

                if (rec.wasHarvested)
                {
                    totalHarvests++;
                    farmTotalYieldKgHa += rec.finalYieldKgHa;
                    farmIrrigations += rec.irrigationCount;
                    farmFertilizations += rec.fertilizerCount;
                    farmNitrogenApplied += rec.totalNitrogenAppliedKgHa;

                    sb.AppendLine($"• {field.FieldName} ({field.SoilTypeName}) — {rec.cropName}");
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
                    sb.AppendLine($"• {field.FieldName} — {rec.cropName} (Cleared before harvest: {string.Join("; ", rec.stressEvents)})");
                }
            }
        }

        if (totalHarvests == 0)
            sb.AppendLine("• No crops harvested during this period.");

        sb.AppendLine();
        sb.AppendLine("=== FIELD STATUS & ONGOING CROPS ===");

        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] != null)
                sb.AppendLine("• " + fields[i].GetOngoingSeasonStatusLine());
        }

        sb.AppendLine();
        sb.AppendLine("=== FARM-WIDE TOTALS (NON-FINANCIAL) ===");
        sb.AppendLine($"• Harvested Plots: {totalHarvests} | Combined Harvested Yield: {farmTotalYieldKgHa:F0} kg/ha");
        sb.AppendLine($"• Completed-Cycle Inputs: {farmIrrigations} irrigations | {farmFertilizations} fertilizer applications ({farmNitrogenApplied:F0} kg/ha N applied)");

        return new SeasonSummaryReport
        {
            year = year,
            season = season,
            title = $"Year {year} — {season}{headerSuffix}",
            formattedReport = sb.ToString()
        };
    }
}
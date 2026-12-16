using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class WeatherMonitorUI : MonoBehaviour
{
    [Serializable]
    public struct DayCardUI
    {
        public TMP_Text dayLabel;
        public Image weatherIcon;
        public TMP_Text tempText;
        public TMP_Text precipText;
        public Graphic highlightBorder;
    }

    [Header("7-Day Forecast Strip")]
    [SerializeField] private DayCardUI[] dayCards = new DayCardUI[7];

    [Header("Live, Regional Climate & Crop Warnings")]
    [SerializeField] private TMP_Text liveWeatherText;
    [SerializeField] private TMP_Text climateSummaryText;
    [FormerlySerializedAs("farmingCharacteristicsText")]
    [SerializeField] private TMP_Text cropWarningsText;

    [Header("Warning Lookahead")]
    [SerializeField] private float warningLookaheadHours = 48f;
    [SerializeField] private float heavyRain24hThresholdMm = 15f;

    [Header("Weather Icons (Assets/Sprites/lucide-weather)")]
    [SerializeField] private Sprite sunIcon;
    [SerializeField] private Sprite partlyCloudyIcon;
    [SerializeField] private Sprite cloudyIcon;
    [SerializeField] private Sprite overcastIcon;
    [SerializeField] private Sprite fogIcon;
    [SerializeField] private Sprite drizzleIcon;
    [SerializeField] private Sprite rainIcon;
    [SerializeField] private Sprite heavyRainIcon;
    [SerializeField] private Sprite snowIcon;
    [SerializeField] private Sprite hailIcon;
    [SerializeField] private Sprite thunderstormIcon;

    private const string TimeFormat = "yyyy-MM-dd HH:mm";

    private WeatherDataPoint[] lastDataPoints;
    private WeatherDataPoint lastCurrentPoint;
    private DateTime lastForecastDate = DateTime.MinValue;
    private float warningRefreshTimer;

    private void Update()
    {
        if (WeatherDataManager.Instance == null)
            return;

        WeatherDataPoint currentWeather = WeatherDataManager.Instance.CurrentDataPoint;
        WeatherDataPoint[] points = WeatherDataManager.Instance.WeatherDataPoints;

        bool currentChanged = currentWeather != lastCurrentPoint;
        if (currentChanged)
        {
            lastCurrentPoint = currentWeather;
            UpdateLiveWeather(currentWeather);
        }

        bool datasetChanged = points != null && points.Length > 0 && points != lastDataPoints;
        if (datasetChanged)
        {
            lastDataPoints = points;
            UpdateRegionalClimate(points);
        }

        DateTime currentDt = DateTime.MinValue;
        bool hasValidDate = currentWeather != null &&
            DateTime.TryParseExact(currentWeather.time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out currentDt);

        if (points != null && points.Length > 0 && hasValidDate)
        {
            if (datasetChanged || currentDt.Date != lastForecastDate)
            {
                lastForecastDate = currentDt.Date;
                UpdateWeeklyForecast(points, currentDt.Date);
            }
        }

        // Refresh crop warnings on weather/region change or every 0.5s for newly planted fields / equipped seeds
        warningRefreshTimer += Time.deltaTime;
        if (currentChanged || datasetChanged || warningRefreshTimer >= 0.5f)
        {
            warningRefreshTimer = 0f;
            if (hasValidDate && points != null && points.Length > 0)
                UpdateCropWarnings(points, currentWeather, currentDt);
        }
    }

    private void UpdateLiveWeather(WeatherDataPoint currentWeather)
    {
        if (liveWeatherText == null) return;

        if (currentWeather != null)
        {
            liveWeatherText.text =
                $"<b>Now  ·  {currentWeather.time}</b>\n" +
                $"<b>{currentWeather.temprature:F1} °C</b>  ·  {currentWeather.weather}\n" +
                $"Precip: {currentWeather.precipitation:F1} mm  ·  Humidity: {currentWeather.humidity:F0}%";
        }
        else
        {
            liveWeatherText.text = "Weather Data Unavailable";
        }
    }

    private void UpdateWeeklyForecast(WeatherDataPoint[] points, DateTime startDate)
    {
        int cardCount = dayCards != null ? dayCards.Length : 0;
        if (cardCount == 0) return;

        float[] highTemp = new float[cardCount];
        float[] lowTemp = new float[cardCount];
        float[] totalPrecip = new float[cardCount];
        int[] totalSlots = new int[cardCount];
        int[] rainySlots = new int[cardCount];
        int[] worstSeverity = new int[cardCount];
        string[] dominantWeather = new string[cardCount];

        for (int d = 0; d < cardCount; d++)
        {
            highTemp[d] = float.MinValue;
            lowTemp[d] = float.MaxValue;
            worstSeverity[d] = -1;
        }

        for (int i = 0; i < points.Length; i++)
        {
            if (!DateTime.TryParseExact(points[i].time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                continue;

            int dayOffset = (dt.Date - startDate).Days;
            if (dayOffset < 0 || dayOffset >= cardCount)
                continue;

            float t = points[i].temprature;
            if (t > highTemp[dayOffset]) highTemp[dayOffset] = t;
            if (t < lowTemp[dayOffset]) lowTemp[dayOffset] = t;

            float p = Mathf.Max(0f, points[i].precipitation);
            totalPrecip[dayOffset] += p;
            totalSlots[dayOffset]++;
            if (p > 0.05f) rainySlots[dayOffset]++;

            string w = points[i].weather ?? string.Empty;
            int sev = GetConditionSeverity(w);
            if (sev > worstSeverity[dayOffset])
            {
                worstSeverity[dayOffset] = sev;
                dominantWeather[dayOffset] = w;
            }
        }

        for (int d = 0; d < cardCount; d++)
        {
            DayCardUI card = dayCards[d];
            DateTime date = startDate.AddDays(d);

            if (card.highlightBorder != null)
                card.highlightBorder.enabled = (d == 0);

            if (card.dayLabel != null)
                card.dayLabel.text = (d == 0)
                    ? "Today"
                    : date.ToString("ddd dd", CultureInfo.InvariantCulture);

            if (totalSlots[d] == 0)
            {
                if (card.tempText != null) card.tempText.text = "--";
                if (card.precipText != null) card.precipText.text = "--";
                continue;
            }

            if (card.weatherIcon != null)
                card.weatherIcon.sprite = GetWeatherSprite(dominantWeather[d]);

            if (card.tempText != null)
                card.tempText.text = $"<b>{Mathf.RoundToInt(highTemp[d])}°</b> <color=#9E9E9E>{Mathf.RoundToInt(lowTemp[d])}°</color>";

            if (card.precipText != null)
            {
                int rainPercent = Mathf.RoundToInt((rainySlots[d] / (float)totalSlots[d]) * 100f);
                card.precipText.text = totalPrecip[d] >= 0.1f
                    ? $"{rainPercent}% ({totalPrecip[d]:F1}mm)"
                    : $"{rainPercent}%";
            }
        }
    }

    private void UpdateRegionalClimate(WeatherDataPoint[] points)
    {
        if (climateSummaryText == null) return;

        float minTemp = float.MaxValue, maxTemp = float.MinValue, tempSum = 0f, humSum = 0f;
        float springRain = 0f, summerRain = 0f, autumnRain = 0f, winterRain = 0f;
        bool hasSpring = false, hasSummer = false, hasAutumn = false, hasWinter = false;

        for (int i = 0; i < points.Length; i++)
        {
            float t = points[i].temprature;
            if (t < minTemp) minTemp = t;
            if (t > maxTemp) maxTemp = t;
            tempSum += t;
            humSum += points[i].humidity;

            if (DateTime.TryParseExact(points[i].time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
            {
                float rain = Mathf.Max(0f, points[i].precipitation);
                if (dt.Month >= 3 && dt.Month <= 5) { springRain += rain; hasSpring = true; }
                else if (dt.Month >= 6 && dt.Month <= 8) { summerRain += rain; hasSummer = true; }
                else if (dt.Month >= 9 && dt.Month <= 11) { autumnRain += rain; hasAutumn = true; }
                else { winterRain += rain; hasWinter = true; }
            }
        }

        float avgTemp = tempSum / points.Length;
        float avgHum = humSum / points.Length;
        float totalRain = springRain + summerRain + autumnRain + winterRain;

        List<string> seasonParts = new List<string>();
        if (hasSpring) seasonParts.Add($"Spring {springRain:F0}mm");
        if (hasSummer) seasonParts.Add($"Summer {summerRain:F0}mm");
        if (hasAutumn) seasonParts.Add($"Autumn {autumnRain:F0}mm");
        if (hasWinter) seasonParts.Add($"Winter {winterRain:F0}mm");

        string climateTag;
        if (maxTemp >= 34f && totalRain < 350f) climateTag = "Hot & Dry (high irrigation need)";
        else if (avgTemp >= 22f && avgHum >= 75f) climateTag = "Hot & Humid (disease & drainage watch)";
        else if (minTemp <= -5f) climateTag = "Cold / Frost-Prone (short growing window)";
        else if (totalRain > 1100f) climateTag = "Wet / Heavy Rain (waterlogging risk)";
        else climateTag = "Temperate (open-field friendly)";

        climateSummaryText.text =
            $"<b>Regional Climate</b>  ·  {minTemp:F0}°C to {maxTemp:F0}°C (Avg {avgTemp:F1}°C)\n" +
            $"Rain: {string.Join(" · ", seasonParts)}\n" +
            $"<color=#C8E6C9>{climateTag}</color>";
    }

    private void UpdateCropWarnings(WeatherDataPoint[] points, WeatherDataPoint currentWeather, DateTime currentDt)
    {
        if (cropWarningsText == null) return;

        float minTempAhead = currentWeather.temprature;
        float maxTempAhead = currentWeather.temprature;
        float rain24h = 0f;
        float rain48h = 0f;

        for (int i = 0; i < points.Length; i++)
        {
            if (!DateTime.TryParseExact(points[i].time, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                continue;

            double hoursAhead = (dt - currentDt).TotalHours;
            if (hoursAhead < 0d || hoursAhead > warningLookaheadHours)
                continue;

            if (points[i].temprature < minTempAhead) minTempAhead = points[i].temprature;
            if (points[i].temprature > maxTempAhead) maxTempAhead = points[i].temprature;

            float rain = Mathf.Max(0f, points[i].precipitation);
            rain48h += rain;
            if (hoursAhead <= 24d)
                rain24h += rain;
        }

        List<string> warnings = new List<string>();
        HashSet<string> checkedCrops = new HashSet<string>();
        int monitoredCropCount = 0;

        // 1. Check all planted fields
        if (FieldManager.Instance != null && FieldManager.Instance.Fields != null)
        {
            IReadOnlyList<FieldData> fields = FieldManager.Instance.Fields;
            for (int i = 0; i < fields.Count; i++)
            {
                FieldData field = fields[i];
                if (field == null || !field.HasActiveCrop || field.ActiveCrop == null)
                    continue;

                monitoredCropCount++;
                CropSO crop = field.ActiveCrop;
                checkedCrops.Add(crop.CropName);

                EvaluateCropRisks(crop, field.FieldName, field.SoilMoisture, minTempAhead, maxTempAhead, rain24h, rain48h, warnings);
            }
        }

        // 2. Also check currently equipped seed packet (pre-planting warning)
        CropSO equippedSeed = HotbarManager.Instance != null ? HotbarManager.Instance.EquippedSeedCrop : null;
        if (equippedSeed != null && !checkedCrops.Contains(equippedSeed.CropName))
        {
            monitoredCropCount++;
            EvaluateCropRisks(equippedSeed, "Selected Seed", -1f, minTempAhead, maxTempAhead, rain24h, rain48h, warnings);
        }

        // 3. Avoid irrelevant warnings when nothing is planted/selected or no risks apply
        if (monitoredCropCount == 0)
        {
            cropWarningsText.text = "<color=#9E9E9E>No crops planted or selected — weather risks appear here when a crop is active.</color>";
            return;
        }

        if (warnings.Count == 0)
        {
            cropWarningsText.text = "<color=#A5D6A7><b>Crop Weather Status:</b> All active crops safe — no frost, heat, drought, or heavy rain risks in the next 48h.</color>";
            return;
        }

        int displayCount = Mathf.Min(warnings.Count, 2);
        string body = string.Join("\n", warnings.GetRange(0, displayCount));
        if (warnings.Count > displayCount)
            body += $"  <color=#FFCC80>(+{warnings.Count - displayCount} more)</color>";

        cropWarningsText.text = body;
    }

    private void EvaluateCropRisks(
        CropSO crop,
        string sourceLabel,
        float soilMoisture,
        float minTempAhead,
        float maxTempAhead,
        float rain24h,
        float rain48h,
        List<string> warnings)
    {
        if (minTempAhead <= crop.FrostLethalTempC)
        {
            warnings.Add($"<color=#FF6B6B><b>FROST ({crop.CropName} · {sourceLabel}):</b></color> Forecast {minTempAhead:F0}°C reaches lethal frost ({crop.FrostLethalTempC:F0}°C) — can kill the crop.");
        }
        else if (minTempAhead <= crop.FrostLethalTempC + 2f)
        {
            warnings.Add($"<color=#FFB74D><b>FROST RISK ({crop.CropName} · {sourceLabel}):</b></color> Near-freezing low ({minTempAhead:F0}°C) may damage tissue and stall growth.");
        }

        if (maxTempAhead >= crop.HeatStressTempC)
        {
            warnings.Add($"<color=#FFB74D><b>HEAT ({crop.CropName} · {sourceLabel}):</b></color> Forecast {maxTempAhead:F0}°C exceeds {crop.HeatStressTempC:F0}°C — causes heat stress and faster water loss.");
        }

        if (soilMoisture >= 0f && soilMoisture < crop.OptimalMoistureRange.x + 5f && rain48h < 2f)
        {
            warnings.Add($"<color=#FFB74D><b>DROUGHT ({crop.CropName} · {sourceLabel}):</b></color> Dry soil ({soilMoisture:F0}%) with no rain in 48h — irrigate to prevent yield loss.");
        }

        bool highMoisture = soilMoisture >= 0f && soilMoisture >= crop.OptimalMoistureRange.y - 5f;
        if (rain24h >= heavyRain24hThresholdMm || (highMoisture && rain24h >= 5f))
        {
            warnings.Add($"<color=#81D4FA><b>HEAVY RAIN ({crop.CropName} · {sourceLabel}):</b></color> {rain24h:F0}mm in 24h risks waterlogging roots and fungal disease.");
        }
    }

    private int GetConditionSeverity(string weather)
    {
        string w = weather.ToLowerInvariant();
        bool hasPrecip = w.Contains("precipitation") && !w.Contains("no precipitation");

        if (w.Contains("thunderstorm")) return 10;
        if (w.Contains("blizzard")) return 9;
        if (w.Contains("hail")) return 8;
        if (w.Contains("heavy snow") || w.Contains("snow")) return 7;
        if (w.Contains("heavy rain") || (hasPrecip && w.Contains("heavy"))) return 6;
        if (w.Contains("rain") || hasPrecip) return w.Contains("light") ? 4 : 5;
        if (w.Contains("fog")) return 3;
        if (w.Contains("overcast")) return 2;
        if (w.Contains("cloudy")) return 1;
        return 0;
    }

    private Sprite GetWeatherSprite(string weather)
    {
        if (string.IsNullOrEmpty(weather)) return sunIcon;
        string w = weather.ToLowerInvariant();
        bool hasPrecip = w.Contains("precipitation") && !w.Contains("no precipitation");

        if (w.Contains("thunderstorm")) return thunderstormIcon;
        if (w.Contains("hail")) return hailIcon;
        if (w.Contains("blizzard") || w.Contains("snow")) return snowIcon;
        if (w.Contains("heavy rain") || (hasPrecip && w.Contains("heavy"))) return heavyRainIcon;
        if (w.Contains("light rain") || (hasPrecip && w.Contains("light"))) return drizzleIcon;
        if (w.Contains("rain") || hasPrecip) return rainIcon;
        if (w.Contains("fog")) return fogIcon;
        if (w.Contains("partly cloudy")) return partlyCloudyIcon;
        if (w.Contains("overcast")) return overcastIcon;
        if (w.Contains("cloudy")) return cloudyIcon;
        return sunIcon;
    }
}

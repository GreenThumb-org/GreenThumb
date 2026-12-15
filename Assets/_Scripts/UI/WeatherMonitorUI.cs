using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

public class WeatherMonitorUI : MonoBehaviour
{
    [Header("Monitor UI")]
    [SerializeField] private TMP_Text weatherStatsText;
    [SerializeField] private TMP_Text climateSummaryText;
    [SerializeField] private TMP_Text farmingCharacteristicsText;

    private WeatherDataPoint[] lastDataPoints;

    private void Update()
    {
        if (WeatherDataManager.Instance == null)
            return;

        WeatherDataPoint currentWeather = WeatherDataManager.Instance.CurrentDataPoint;

        if (currentWeather != null)
            weatherStatsText.text =
                $"Time: {currentWeather.time}\n" +
                $"Condition: {currentWeather.weather}\n" +
                $"Temp: {currentWeather.temprature:F1} °C\n" +
                $"Precip: {currentWeather.precipitation:F1} mm\n" +
                $"Humidity: {currentWeather.humidity:F0}%";
        else
            weatherStatsText.text = "Weather Data Unavailable";

        WeatherDataPoint[] points = WeatherDataManager.Instance.WeatherDataPoints;
        if (points != null && points.Length > 0 && points != lastDataPoints)
        {
            lastDataPoints = points;
            UpdateClimateCharacteristics(points);
        }
    }

    private void UpdateClimateCharacteristics(WeatherDataPoint[] points)
    {
        float minTemp = float.MaxValue;
        float maxTemp = float.MinValue;
        float tempSum = 0f;
        float humSum = 0f;

        float springRain = 0f, summerRain = 0f, autumnRain = 0f, winterRain = 0f;

        for (int i = 0; i < points.Length; i++)
        {
            float t = points[i].temprature;
            if (t < minTemp) minTemp = t;
            if (t > maxTemp) maxTemp = t;
            tempSum += t;
            humSum += points[i].humidity;

            if (DateTime.TryParseExact(points[i].time, "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
            {
                float rain = Mathf.Max(0f, points[i].precipitation);
                if (dt.Month >= 3 && dt.Month <= 5) springRain += rain;
                else if (dt.Month >= 6 && dt.Month <= 8) summerRain += rain;
                else if (dt.Month >= 9 && dt.Month <= 11) autumnRain += rain;
                else winterRain += rain;
            }
        }

        float avgTemp = tempSum / points.Length;
        float avgHum = humSum / points.Length;
        float totalRain = springRain + summerRain + autumnRain + winterRain;

        climateSummaryText.text =
            $"<b>Temperature Range</b>\n" +
            $"Min: {minTemp:F1} °C | Avg: {avgTemp:F1} °C | Max: {maxTemp:F1} °C\n\n" +
            $"<b>Seasonal Precipitation</b>\n" +
            $"Spring: {springRain:F0} mm | Summer: {summerRain:F0} mm\n" +
            $"Autumn: {autumnRain:F0} mm | Winter: {winterRain:F0} mm";

        StringBuilder traits = new StringBuilder("<b>Farming Characteristics</b>\n");
        if (minTemp <= 0f) traits.AppendLine("• Frost risk in cold months");
        if (maxTemp >= 32f) traits.AppendLine("• High heat stress & irrigation demand");
        if (totalRain < 300f) traits.AppendLine("• Dry climate — drought risk");
        else if (totalRain > 1200f) traits.AppendLine("• Heavy rainfall — waterlogging & disease risk");
        else traits.AppendLine("• Moderate rainfall — suitable for open-field crops");
        if (avgHum >= 75f) traits.AppendLine("• High humidity — watch for fungal/pest pressure");

        farmingCharacteristicsText.text = traits.ToString();
    }
}
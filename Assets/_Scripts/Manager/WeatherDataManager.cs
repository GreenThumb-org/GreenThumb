using System.Globalization;
using UnityEngine;

public class WeatherDataManager : MonoBehaviour
{
    [SerializeField] public WeatherDataPoint[] WeatherDataPoints;

    [SerializeField]
    [Tooltip("FileName needs to be without .csv ending")]
    private string DataFileName = "";

    [SerializeField]
    [Tooltip("The year that the weather data gets pulled from")]
    private int SelectedYear = 2010;

    public static WeatherDataManager Instance { get; private set; }
    public WeatherDataPoint CurrentDataPoint;

    public string CurrentLocationFile => DataFileName;
    public int CurrentDatasetYear => SelectedYear;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.parent = null;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        LoadRegionWeather(DataFileName, SelectedYear, resetFields: false);
    }

    public void LoadRegionWeather(string fileName, int year, bool resetFields = true, RegionSO newRegion = null)
    {
        DataFileName = fileName;
        SelectedYear = year;

        GetWeatherData getWeatherData = new GetWeatherData();
        getWeatherData.GetData(DataFileName, SelectedYear);

        if (WeatherDataPoints == null || WeatherDataPoints.Length == 0)
        {
            Debug.LogWarning("WeatherDataManager: No weather data points loaded.");
            return;
        }

        int springStartIndex = FindSpringStartIndex();
        CurrentDataPoint = WeatherDataPoints[springStartIndex];

        if (resetFields && FieldManager.Instance != null)
            FieldManager.Instance.InitializeNewFarm(newRegion);

        if (TimeManager.Instance != null)
            TimeManager.Instance.BeginTime(springStartIndex);
    }

    public int FindSpringStartIndex()
    {
        if (WeatherDataPoints == null || WeatherDataPoints.Length == 0)
            return 0;

        const string timeFormat = "yyyy-MM-dd HH:mm";
        int firstMarchIndex = -1;

        for (int i = 0; i < WeatherDataPoints.Length; i++)
        {
            if (System.DateTime.TryParseExact(WeatherDataPoints[i].time, timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTime dt))
            {
                if (dt.Month == 3)
                {
                    if (firstMarchIndex < 0)
                        firstMarchIndex = i;

                    if (dt.Day == 1 && dt.Hour >= 6)
                        return i;
                }
            }
        }

        return firstMarchIndex >= 0 ? firstMarchIndex : 0;
    }

    public void PrintCurrentDataPoint()
    {
        if (CurrentDataPoint == null)
            return;

        Debug.Log($"Time: {CurrentDataPoint.time} | Temp: {CurrentDataPoint.temprature} | Precip: {CurrentDataPoint.precipitation} | Weather: {CurrentDataPoint.weather} | Humidity: {CurrentDataPoint.humidity}");
    }
}
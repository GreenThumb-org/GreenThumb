using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

public enum FarmSeason
{
    Spring,
    Summer,
    Autumn,
    Winter
}

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }
    public static event Action OnTimeAdvanced;

    [Header("Tick Speed")]
    [Tooltip("time intervals add up, when reaching TimeProgressionUnit, 1 playable hour elapses")]
    [SerializeField] private float TimeProgessionSpeed = 0.25f;
    [SerializeField] private float TimeProgressionUnit = 1f;
    [SerializeField] public bool IsPaused;

    [Header("Seasonal Compression")]
    [Tooltip("Playable days per season (10 days/season = 40 days/year).")]
    [Range(7, 60)][SerializeField] private int playableDaysPerSeason = 10;
    [Range(0, 23)][SerializeField] private int dayStartHour = 6;

    private Coroutine timeCoroutine;
    private int currentDataIndex;
    private float calendarHoursAccumulator;

    private int currentYear = 1;
    private FarmSeason currentSeason = FarmSeason.Spring;
    private int currentDayInSeason = 1;
    private int currentHourOfDay = 6;

    public int PlayableDaysPerSeason => playableDaysPerSeason;
    public int CurrentYear => currentYear;
    public FarmSeason CurrentSeason => currentSeason;
    public int CurrentDayInSeason => currentDayInSeason;
    public int CurrentHourOfDay => currentHourOfDay;
    public bool IsOffSeason => currentSeason == FarmSeason.Winter;

    public float CalendarCompressionMultiplier => 365f / Mathf.Max(4f, playableDaysPerSeason * 4f);

    public string SeasonActivityHint => currentSeason switch
    {
        FarmSeason.Spring => "Planning, Soil Prep & Sowing",
        FarmSeason.Summer => "Crop Growth, Irrigation & Scouting",
        FarmSeason.Autumn => "Harvest Window & Soil Recovery",
        FarmSeason.Winter => "Off-Season (Review Logs or Skip to Spring)",
        _ => string.Empty
    };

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

    public void BeginTime(int startDataIndex = -1)
    {
        if (timeCoroutine != null)
            StopCoroutine(timeCoroutine);

        if (WeatherDataManager.Instance != null && WeatherDataManager.Instance.WeatherDataPoints != null && WeatherDataManager.Instance.WeatherDataPoints.Length > 0)
        {
            currentDataIndex = startDataIndex >= 0 ? Mathf.Clamp(startDataIndex, 0, WeatherDataManager.Instance.WeatherDataPoints.Length - 1) : WeatherDataManager.Instance.FindSpringStartIndex();
            WeatherDataManager.Instance.CurrentDataPoint = WeatherDataManager.Instance.WeatherDataPoints[currentDataIndex];
        }
        else
            currentDataIndex = 0;

        currentYear = 1;
        currentSeason = FarmSeason.Spring;
        currentDayInSeason = 1;
        currentHourOfDay = dayStartHour;
        calendarHoursAccumulator = 0f;

        OnTimeAdvanced?.Invoke();
        timeCoroutine = StartCoroutine(RunTimeLoop());
    }

    private IEnumerator RunTimeLoop()
    {
        float timeStepCounter = 0f;

        if (TimeProgessionSpeed <= 0f || TimeProgressionUnit <= 0f)
        {
            Debug.LogError("Time progression speed and unit must be greater than zero.");
            yield break;
        }

        if (WeatherDataManager.Instance == null || WeatherDataManager.Instance.WeatherDataPoints == null || WeatherDataManager.Instance.WeatherDataPoints.Length == 0)
            yield break;

        while (true)
        {
            if (IsPaused)
            {
                yield return null;
                continue;
            }

            timeStepCounter += TimeProgessionSpeed;

            if (timeStepCounter >= TimeProgressionUnit)
            {
                timeStepCounter -= TimeProgressionUnit;
                AdvancePlayableHours(1);
            }

            yield return new WaitForSeconds(1f);
        }
    }

    public void AdvancePlayableHours(int playableHours)
    {
        DayNightVisualizer.Instance.ProgressSun();
        if (playableHours <= 0 || WeatherDataManager.Instance == null || WeatherDataManager.Instance.WeatherDataPoints == null)
            return;

        WeatherDataPoint[] points = WeatherDataManager.Instance.WeatherDataPoints;
        if (points.Length == 0)
            return;

        for (int h = 0; h < playableHours; h++)
        {
            StepPlayableClockOneHour();

            calendarHoursAccumulator += CalendarCompressionMultiplier;
            int targetCalendarHours = Mathf.FloorToInt(calendarHoursAccumulator);
            calendarHoursAccumulator -= targetCalendarHours;

            float simulatedCalendarHours = 0f;
            int safetySteps = 0;

            while (simulatedCalendarHours < targetCalendarHours && safetySteps < 48)
            {
                safetySteps++;
                int nextIndex = (currentDataIndex + 1) % points.Length;
                WeatherDataPoint prevPoint = points[currentDataIndex];
                WeatherDataPoint nextPoint = points[nextIndex];

                float stepHours = GetHoursElapsedOrFallback(prevPoint, nextPoint, 1f);
                currentDataIndex = nextIndex;
                WeatherDataManager.Instance.CurrentDataPoint = nextPoint;

                if (FieldManager.Instance != null)
                    FieldManager.Instance.SimulateAllFields(nextPoint, stepHours);

                simulatedCalendarHours += stepHours;
            }
        }

        if (WeatherVisualManager.Instance != null)
            WeatherVisualManager.Instance.UpdateParticleSystem();

        OnTimeAdvanced?.Invoke();
    }

    public void SleepToNextDay()
    {
        int hoursUntilMorning = (dayStartHour - currentHourOfDay + 24) % 24;
        if (hoursUntilMorning == 0)
            hoursUntilMorning = 24;

        AdvancePlayableHours(hoursUntilMorning);
    }

    public void SkipOffSeasonToSpring()
    {
        if (currentSeason != FarmSeason.Winter)
            return;

        StartNextSpring();
    }

    private void StepPlayableClockOneHour()
    {
        currentHourOfDay++;
        if (currentHourOfDay < 24)
            return;

        currentHourOfDay = 0;
        currentDayInSeason++;

        if (currentDayInSeason <= playableDaysPerSeason)
            return;

        currentDayInSeason = 1;
        if (currentSeason == FarmSeason.Winter)
        {
            currentSeason = FarmSeason.Spring;
            currentYear++;
        }
        else
            currentSeason = (FarmSeason)((int)currentSeason + 1);
    }

    private float GetHoursElapsedOrFallback(WeatherDataPoint previousDataPoint, WeatherDataPoint nextDataPoint, float fallbackHours)
    {
        const string timeFormat = "yyyy-MM-dd HH:mm";
        if (!DateTime.TryParseExact(previousDataPoint.time, timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime previousTime) || !DateTime.TryParseExact(nextDataPoint.time, timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime nextTime))
            return fallbackHours;

        float hours = (float)(nextTime - previousTime).TotalHours;
        return hours > 0f ? hours : fallbackHours;
    }

    public void CompleteGrowingSeasonToOffSeason()
    {
        if (currentSeason == FarmSeason.Winter)
        {
            OnTimeAdvanced?.Invoke();
            return;
        }

        if (FieldManager.Instance != null)
            FieldManager.Instance.PrepareFieldsForNewSpring();

        currentSeason = FarmSeason.Winter;
        currentDayInSeason = 1;
        currentHourOfDay = dayStartHour;
        calendarHoursAccumulator = 0f;

        OnTimeAdvanced?.Invoke();
    }

    public void StartNextSpring()
    {
        currentYear++;
        currentSeason = FarmSeason.Spring;
        currentDayInSeason = 1;
        currentHourOfDay = dayStartHour;
        calendarHoursAccumulator = 0f;

        if (WeatherDataManager.Instance != null && WeatherDataManager.Instance.WeatherDataPoints != null && WeatherDataManager.Instance.WeatherDataPoints.Length > 0)
        {
            currentDataIndex = WeatherDataManager.Instance.FindSpringStartIndex();
            WeatherDataManager.Instance.CurrentDataPoint = WeatherDataManager.Instance.WeatherDataPoints[currentDataIndex];
        }

        if (FieldManager.Instance != null)
            FieldManager.Instance.PrepareFieldsForNewSpring();

        if (WeatherVisualManager.Instance != null)
            WeatherVisualManager.Instance.UpdateParticleSystem();

        OnTimeAdvanced?.Invoke();
    }

    public void ToggleTimeStop()
    {
        IsPaused = !IsPaused;
        OnTimeAdvanced?.Invoke();
    }

    public void StopTime()
    {
        if (timeCoroutine != null)
        {
            StopCoroutine(timeCoroutine);
            timeCoroutine = null;
        }
    }
}
using System.Collections;
using System.Globalization;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Tooltip("Time intervals add up when reaching 1 they move to the next data Point")]
    [SerializeField] private float TimeProgessionSpeed = 0.1f;

    [Tooltip("The number which has to be reached to get to the next data point")]
    [SerializeField] private float TimeProgressionUnit = 1f;

    [Tooltip("When False The game Time is running when true it is stopped")]
    [SerializeField] public bool IsPaused;

    private Coroutine timeCoroutine;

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

    public IEnumerator StartTime()
    {
        int timeCounter = 0;
        float timeStepCounter = 0f;

        if (TimeProgessionSpeed <= 0f || TimeProgressionUnit <= 0f)
        {
            Debug.LogError("Time progression speed and unit must be greater than zero.");
            yield break;
        }

        if (WeatherDataManager.Instance == null || WeatherDataManager.Instance.WeatherDataPoints == null || WeatherDataManager.Instance.WeatherDataPoints.Length == 0)
            yield break;

        WeatherDataManager.Instance.CurrentDataPoint = WeatherDataManager.Instance.WeatherDataPoints[0];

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
                int nextTimeCounter = timeCounter + 1;

                if (nextTimeCounter >= WeatherDataManager.Instance.WeatherDataPoints.Length)
                    yield break;

                WeatherDataPoint previousDataPoint = WeatherDataManager.Instance.WeatherDataPoints[timeCounter];
                WeatherDataPoint nextDataPoint = WeatherDataManager.Instance.WeatherDataPoints[nextTimeCounter];

                if (!TryGetHoursElapsed(previousDataPoint, nextDataPoint, out float hoursElapsed))
                    yield break;

                timeCounter = nextTimeCounter;
                WeatherDataManager.Instance.CurrentDataPoint = nextDataPoint;

                if (FieldManager.Instance != null)
                    FieldManager.Instance.SimulateAllFields(nextDataPoint, hoursElapsed);
                if (WeatherVisualManager.Instance != null)
                    WeatherVisualManager.Instance.UpdateParticleSystem();
            }

            yield return new WaitForSeconds(1f);
        }
    }

    private bool TryGetHoursElapsed(WeatherDataPoint previousDataPoint, WeatherDataPoint nextDataPoint, out float hoursElapsed)
    {
        hoursElapsed = 0f;
        const string timeFormat = "yyyy-MM-dd HH:mm";
        if (!System.DateTime.TryParseExact(previousDataPoint.time, timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTime previousTime) ||
            !System.DateTime.TryParseExact(nextDataPoint.time, timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out System.DateTime nextTime))
        {
            Debug.LogError("Weather data contains an invalid timestamp; time progression stopped.");
            return false;
        }

        hoursElapsed = (float)(nextTime - previousTime).TotalHours;
        if (hoursElapsed <= 0f)
        {
            Debug.LogError("Weather data timestamps must be in ascending order; time progression stopped.");
            return false;
        }

        return true;
    }

    public void ToggleTimeStop()
    {
        IsPaused = !IsPaused;
        if (IsPaused)
            Debug.Log("Paused");
        else
            Debug.Log("Unpaused");
    }

    public void BeginTime()
    {
        if (timeCoroutine != null)
            StopCoroutine(timeCoroutine);

        timeCoroutine = StartCoroutine(StartTime());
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

using System.Collections;
using System.Globalization;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    
    [SerializeField]
    [Tooltip("Time intervals add up when reaching 1 they move to the next data Point")]
    private float TimeProgessionSpeed = 0.1f;
    [SerializeField]
    [Tooltip("The number which has to be reached to get to the next data point")]
    private float TimeProgressionUnit = 1f;
    public static TimeManager Manager;
    [SerializeField]
    [Tooltip("When False The game Time is running when true it is stopped")]
    public bool IsPaused;
    private void Awake()
    {
        if(Manager != null && Manager != this)
        {
            Destroy(this);
        }
        Manager = this;
        DontDestroyOnLoad(Manager);
    }

    public IEnumerator StartTime()
    {
        int TimeCounter = 0;
        float TimeStepCounter = 0;
        if (TimeProgessionSpeed <= 0f || TimeProgressionUnit <= 0f)
        {
            Debug.LogError("Time progression speed and unit must be greater than zero.");
            yield break;
        }

        while (true)
        {
<<<<<<< HEAD
            if (IsPaused)
=======
            if (!IsPaused)
            {
                if(TimeCounter >= WeatherDataManager.Manager.WeatherDataPoints.Length)
                {
                    yield break;
                }else {TimeCounter++;}
                if(TimeStepCounter >= TimeProgressionUnit)
                {
                    WeatherDataManager.Manager.CurrentDataPoint = WeatherDataManager.Manager.WeatherDataPoints[TimeCounter];
                    // WeatherDataManager.Manager.PrintCurrentDataPoint();
                    SoilManager.Manager.ProgressFields();
                    TimeStepCounter = 0;
                }
                TimeStepCounter += TimeProgessionSpeed;
                yield return new WaitForSeconds(1f);
            }
            else
>>>>>>> a576ff73eecf9756fa12abdd664987d52a63f1f0
            {
                yield return null;
                continue;
            }

            TimeStepCounter += TimeProgessionSpeed;
            if (TimeStepCounter >= TimeProgressionUnit)
            {
                TimeStepCounter -= TimeProgressionUnit;
                int nextTimeCounter = TimeCounter + 1;
                if (nextTimeCounter >= WeatherDataManager.Manager.WeatherDataPoints.Length)
                {
                    yield break;
                }

                WeatherDataPoint previousDataPoint = WeatherDataManager.Manager.WeatherDataPoints[TimeCounter];
                WeatherDataPoint nextDataPoint = WeatherDataManager.Manager.WeatherDataPoints[nextTimeCounter];
                if (!TryGetHoursElapsed(previousDataPoint, nextDataPoint, out float hoursElapsed))
                    yield break;

                TimeCounter = nextTimeCounter;
                WeatherDataManager.Manager.CurrentDataPoint = nextDataPoint;
                SoilManager.Manager.ProgressFields(hoursElapsed);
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
    public void StopTime()
    {
        StopCoroutine(StartTime());
    }
    public void ToggleTimeStop()
    {
        IsPaused = !IsPaused;
        if (IsPaused)
        {
            Debug.Log("Paused");
        }
        else
        {
            Debug.Log("Unpaused");
        }
    }
}

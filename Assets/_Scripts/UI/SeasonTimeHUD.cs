using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SeasonTimeHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text seasonClockText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button sleepNextDayButton;
    [SerializeField] private Button skipOffSeasonButton;

    private void OnEnable()
    {
        TimeManager.OnTimeAdvanced += RefreshDisplay;

        if (pauseButton != null)
            pauseButton.onClick.AddListener(OnPauseClicked);
        if (sleepNextDayButton != null)
            sleepNextDayButton.onClick.AddListener(OnSleepClicked);
        if (skipOffSeasonButton != null)
            skipOffSeasonButton.onClick.AddListener(OnSkipWinterClicked);

        RefreshDisplay();
    }

    private void OnDisable()
    {
        TimeManager.OnTimeAdvanced -= RefreshDisplay;

        if (pauseButton != null)
            pauseButton.onClick.RemoveListener(OnPauseClicked);
        if (sleepNextDayButton != null)
            sleepNextDayButton.onClick.RemoveListener(OnSleepClicked);
        if (skipOffSeasonButton != null)
            skipOffSeasonButton.onClick.RemoveListener(OnSkipWinterClicked);
    }

    private void RefreshDisplay()
    {
        TimeManager tm = TimeManager.Instance;
        if (tm == null)
            return;

        if (seasonClockText != null)
        {
            string pauseTag = tm.IsPaused ? " [PAUSED]" : string.Empty;
            seasonClockText.text = $"Year {tm.CurrentYear} — {tm.CurrentSeason} (Day {tm.CurrentDayInSeason}/{tm.PlayableDaysPerSeason}) • {tm.CurrentHourOfDay:00}:00{pauseTag}\n" + $"{tm.SeasonActivityHint}";
        }

        if (skipOffSeasonButton != null)
            skipOffSeasonButton.gameObject.SetActive(tm.IsOffSeason);
    }

    private void OnPauseClicked() => TimeManager.Instance?.ToggleTimeStop();
    private void OnSleepClicked() => TimeManager.Instance?.SleepToNextDay();
    private void OnSkipWinterClicked() => TimeManager.Instance?.SkipOffSeasonToSpring();
}
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SeasonTimeHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text seasonClockText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button sleepNextDayButton;
    [SerializeField] private Button endSeasonButton;
    [SerializeField] private Button skipOffSeasonButton;

    private void OnEnable()
    {
        TimeManager.OnTimeAdvanced += RefreshDisplay;

        if (pauseButton != null)
            pauseButton.onClick.AddListener(OnPauseClicked);
        if (sleepNextDayButton != null)
            sleepNextDayButton.onClick.AddListener(OnSleepClicked);
        if (endSeasonButton != null)
            endSeasonButton.onClick.AddListener(OnEndSeasonClicked);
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
        if (endSeasonButton != null)
            endSeasonButton.onClick.RemoveListener(OnEndSeasonClicked);
        if (skipOffSeasonButton != null)
            skipOffSeasonButton.onClick.RemoveListener(OnSkipWinterClicked);
    }

    private void RefreshDisplay()
    {
        TimeManager tm = TimeManager.Instance;
        if (tm == null)
            return;

        bool allHarvested = SeasonSummaryManager.Instance != null && SeasonSummaryManager.Instance.AreAllCropsHarvested;

        if (seasonClockText != null)
        {
            string pauseTag = tm.IsPaused ? " [PAUSED]" : string.Empty;
            string statusLine = (!tm.IsOffSeason && allHarvested) ? "All crops harvested — Ready to end growing season" : tm.SeasonActivityHint;

            seasonClockText.text = $"Year {tm.CurrentYear} — {tm.CurrentSeason} (Day {tm.CurrentDayInSeason}/{tm.PlayableDaysPerSeason}) • {tm.CurrentHourOfDay:00}:00{pauseTag}\n" + $"{statusLine}";
        }

        if (endSeasonButton != null)
            endSeasonButton.gameObject.SetActive(!tm.IsOffSeason);

        if (skipOffSeasonButton != null)
            skipOffSeasonButton.gameObject.SetActive(tm.IsOffSeason);
    }

    private void OnPauseClicked() => TimeManager.Instance?.ToggleTimeStop();
    private void OnSleepClicked() => TimeManager.Instance?.SleepToNextDay();
    private void OnEndSeasonClicked()
    {
        if (TabletManager.Instance != null)
            TabletManager.Instance.CloseTablet();
        else
            TabletManager.OnTabletToggled?.Invoke(false);

        TimeManager.Instance?.CompleteGrowingSeasonToOffSeason();
    }
    private void OnSkipWinterClicked() => TimeManager.Instance?.StartNextSpring();
}
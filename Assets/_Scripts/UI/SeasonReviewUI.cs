using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SeasonReviewUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject reviewPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Button previousSeasonButton;
    [SerializeField] private Button nextSeasonButton;
    [SerializeField] private Button startNextSpringButton;
    [SerializeField] private TMP_Text startNextSpringButtonText;
    [SerializeField] private Button closeButton;

    [Header("Shortcut Keys")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Y;
    [SerializeField] private KeyCode startNextSpringKey = KeyCode.Return;

    private int viewedReportIndex = -1;

    private void OnEnable()
    {
        if (previousSeasonButton != null)
            previousSeasonButton.onClick.AddListener(ShowPreviousReport);
        if (nextSeasonButton != null)
            nextSeasonButton.onClick.AddListener(ShowNextReport);
        if (startNextSpringButton != null)
            startNextSpringButton.onClick.AddListener(OnStartNextSpringClicked);
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        if (previousSeasonButton != null)
            previousSeasonButton.onClick.RemoveListener(ShowPreviousReport);
        if (nextSeasonButton != null)
            nextSeasonButton.onClick.RemoveListener(ShowNextReport);
        if (startNextSpringButton != null)
            startNextSpringButton.onClick.RemoveListener(OnStartNextSpringClicked);
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);
    }

    private void Update()
    {
        if (toggleKey != KeyCode.None && Input.GetKeyDown(toggleKey))
        {
            if (reviewPanel != null && reviewPanel.activeSelf)
                Close();
            else
                OpenLatestReport();
        }

        if (reviewPanel != null && reviewPanel.activeSelf && startNextSpringKey != KeyCode.None && Input.GetKeyDown(startNextSpringKey) && TimeManager.Instance != null && TimeManager.Instance.IsOffSeason)
            OnStartNextSpringClicked();
    }

    public void OpenLatestReport()
    {
        if (SeasonSummaryManager.Instance == null || reviewPanel == null)
            return;

        int count = SeasonSummaryManager.Instance.Reports.Count;
        viewedReportIndex = count > 0 ? count - 1 : -1;

        reviewPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        TabletManager.OnTabletToggled?.Invoke(true);

        RefreshView();
    }

    public void Close()
    {
        if (reviewPanel != null)
            reviewPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        TabletManager.OnTabletToggled?.Invoke(false);
    }

    private void OnStartNextSpringClicked()
    {
        if (TimeManager.Instance == null)
            return;

        TimeManager.Instance.StartNextSpring();
        Close();
    }

    private void ShowPreviousReport()
    {
        if (viewedReportIndex > 0)
        {
            viewedReportIndex--;
            RefreshView();
        }
    }

    private void ShowNextReport()
    {
        if (SeasonSummaryManager.Instance == null)
            return;

        int maxIndex = SeasonSummaryManager.Instance.Reports.Count;
        if (viewedReportIndex < maxIndex)
        {
            viewedReportIndex++;
            RefreshView();
        }
    }

    private void RefreshView()
    {
        SeasonSummaryManager mgr = SeasonSummaryManager.Instance;
        if (mgr == null)
            return;

        SeasonSummaryReport report = (viewedReportIndex >= 0 && viewedReportIndex < mgr.Reports.Count) ? mgr.Reports[viewedReportIndex] : mgr.GenerateLivePreviewReport();

        if (titleText != null)
            titleText.text = $"Season Review — {report.title}";

        if (bodyText != null)
            bodyText.text = report.formattedReport;

        if (previousSeasonButton != null)
            previousSeasonButton.interactable = viewedReportIndex > 0;

        if (nextSeasonButton != null)
            nextSeasonButton.interactable = viewedReportIndex < mgr.Reports.Count;

        bool isOffSeason = TimeManager.Instance != null && TimeManager.Instance.IsOffSeason;
        if (startNextSpringButton != null)
        {
            startNextSpringButton.gameObject.SetActive(isOffSeason);
            if (startNextSpringButtonText != null && TimeManager.Instance != null)
                startNextSpringButtonText.text = $"Start Next Spring (Year {TimeManager.Instance.CurrentYear + 1})";
        }
    }
}
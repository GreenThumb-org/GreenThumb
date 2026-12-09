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
    [SerializeField] private Button closeButton;

    [Header("Optional Shortcut Key")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Y;

    private int viewedReportIndex = -1;

    private void OnEnable()
    {
        if (previousSeasonButton != null)
            previousSeasonButton.onClick.AddListener(ShowPreviousReport);
        if (nextSeasonButton != null)
            nextSeasonButton.onClick.AddListener(ShowNextReport);
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        if (previousSeasonButton != null)
            previousSeasonButton.onClick.RemoveListener(ShowPreviousReport);
        if (nextSeasonButton != null)
            nextSeasonButton.onClick.RemoveListener(ShowNextReport);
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

        int maxIndex = SeasonSummaryManager.Instance.Reports.Count; // allows viewing live preview at == Count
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

        SeasonSummaryReport report = (viewedReportIndex >= 0 && viewedReportIndex < mgr.Reports.Count)
            ? mgr.Reports[viewedReportIndex]
            : mgr.GenerateLivePreviewReport();

        if (titleText != null)
            titleText.text = $"Season Review — {report.title}";

        if (bodyText != null)
            bodyText.text = report.formattedReport;

        if (previousSeasonButton != null)
            previousSeasonButton.interactable = viewedReportIndex > 0;

        if (nextSeasonButton != null)
            nextSeasonButton.interactable = viewedReportIndex < mgr.Reports.Count;
    }
}
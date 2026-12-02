using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CropInspectionUI : MonoBehaviour
{
    public static CropInspectionUI Instance { get; private set; }

    [Header("Panel & Controls")]
    [SerializeField] private GameObject scoutingPanel;
    [SerializeField] private Button closeButton;

    [Header("Scouting Log Readouts")]
    [SerializeField] private TMP_Text headerText;
    [SerializeField] private TMP_Text cropStatusText;
    [SerializeField] private TMP_Text symptomsText;
    [SerializeField] private TMP_Text pestScoutingText;
    [SerializeField] private TMP_Text comparisonText;

    private bool openedThisFrame;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (!openedThisFrame && scoutingPanel != null && scoutingPanel != gameObject)
            scoutingPanel.SetActive(false);
    }

    private void Update()
    {
        if (scoutingPanel == null || !scoutingPanel.activeSelf)
            return;

        if (openedThisFrame)
        {
            openedThisFrame = false;
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            ClosePanel();
    }

    public void ShowObservation(FieldData field, CropObservationRecord current, CropObservationRecord previous)
    {
        if (field == null || current == null || scoutingPanel == null)
            return;

        openedThisFrame = true;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (headerText != null)
            headerText.text = $"Field Scouting Log — {field.FieldName}\nRecorded: {current.timestamp}";

        if (cropStatusText != null)
            cropStatusText.text = $"Crop: {current.cropName}\n" + $"Stage: {current.growthStage} ({current.growthProgressPercent:F1}%)\n" + $"Canopy Vigor: {current.canopyVigorPercent:F1}%";

        if (symptomsText != null)
            symptomsText.text = "Observable Foliar & Ground Signs:\n• " + string.Join("\n• ", current.observedSymptoms);

        if (pestScoutingText != null)
            pestScoutingText.text = $"Beat-Sheet Pest Sample:\n{current.pestObservation}\n\n" + $"Weed Cover & Pressure:\n{current.weedObservation}";

        if (comparisonText != null)
        {
            if (previous == null)
                comparisonText.text = "Previous Inspection:\nNone recorded for this planting.";
            else
            {
                float vigorDelta = current.canopyVigorPercent - previous.canopyVigorPercent;
                int pestDelta = current.pestCountPerTenLeaves - previous.pestCountPerTenLeaves;
                float weedDelta = current.weedPressurePercent - previous.weedPressurePercent;

                string vigorTrend = vigorDelta > 0.5f ? $"+{vigorDelta:F1}%" : (vigorDelta < -0.5f ? $"{vigorDelta:F1}%" : "Unchanged");
                string pestTrend = pestDelta > 0 ? $"+{pestDelta}" : (pestDelta < 0 ? $"{pestDelta}" : "0");
                string weedTrend = weedDelta > 0.5f ? $"+{weedDelta:F0}%" : (weedDelta < -0.5f ? $"{weedDelta:F0}%" : "Unchanged");

                comparisonText.text = $"Previous ({previous.timestamp}):\n" + $"Stage: {previous.growthStage} ({previous.growthProgressPercent:F1}%) -> {current.growthProgressPercent:F1}%\n" + $"Canopy Vigor: {previous.canopyVigorPercent:F1}% -> {current.canopyVigorPercent:F1}% ({vigorTrend})\n" + $"Pest Count: {previous.pestCountPerTenLeaves} -> {current.pestCountPerTenLeaves} / 10 leaves ({pestTrend})\n" + $"Weed Pressure: {previous.weedPressurePercent:F0}% -> {current.weedPressurePercent:F0}% ({weedTrend})";
            }
        }

        scoutingPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        TabletManager.OnTabletToggled?.Invoke(true);
    }

    public void ClosePanel()
    {
        if (scoutingPanel != null)
            scoutingPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        TabletManager.OnTabletToggled?.Invoke(false);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);
    }
}
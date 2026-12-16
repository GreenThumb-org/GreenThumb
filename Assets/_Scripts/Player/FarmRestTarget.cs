using UnityEngine;

public class FarmRestTarget : MonoBehaviour, IInteractable
{
    public string TargetName => "Farmhouse Rest";

    public FieldData ParentField { get; } = null;

    public bool CanInteract(HotbarItemSO equippedItem) => TimeManager.Instance != null;

    public float GetInteractionDuration(HotbarItemSO equippedItem) => 0.769f;

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        if (TimeManager.Instance == null)
            return string.Empty;

        if (TimeManager.Instance.IsOffSeason)
            return $"[LMB] Start Next Spring (Year {TimeManager.Instance.CurrentYear + 1}, Day 1)";

        if (SeasonSummaryManager.Instance != null && SeasonSummaryManager.Instance.AreAllCropsHarvested)
            return "[LMB] Finish Growing Season & Review Report";

        return "[LMB] Sleep Until Next Morning (06:00)";
    }

    public void Interact(InteractionContext context)
    {
        if (TimeManager.Instance == null)
            return;

        if (TimeManager.Instance.IsOffSeason)
        {
            TimeManager.Instance.StartNextSpring();
            return;
        }

        if (SeasonSummaryManager.Instance != null && SeasonSummaryManager.Instance.AreAllCropsHarvested)
        {
            TimeManager.Instance.CompleteGrowingSeasonToOffSeason();
            return;
        }

        TimeManager.Instance.SleepToNextDay();
    }
}
using UnityEngine;

public class FarmRestTarget : MonoBehaviour, IInteractable
{
    public string TargetName => "Farmhouse Rest";
    public FieldData ParentField { get; } = null;

    public bool CanInteract(HotbarItemSO equippedItem)
    {
        return TimeManager.Instance != null;
    }

    public float GetInteractionDuration(HotbarItemSO equippedItem) => 0.769f;

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        if (TimeManager.Instance == null)
            return string.Empty;

        if (TimeManager.Instance.IsOffSeason)
            return "[LMB] Skip Winter Off-Season to Spring (Day 1)";

        return "[LMB] Sleep Until Next Morning (06:00)";
    }

    public void Interact(InteractionContext context)
    {
        if (TimeManager.Instance == null)
            return;

        if (TimeManager.Instance.IsOffSeason)
            TimeManager.Instance.SkipOffSeasonToSpring();
        else
            TimeManager.Instance.SleepToNextDay();
    }
}
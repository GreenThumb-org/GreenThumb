using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SeedRackItem : MonoBehaviour, IInteractable
{
    [SerializeField] private HotbarItemSO seedHotbarItem;
    [SerializeField] private string rackLabel = "Seed Packet";

    public string TargetName => seedHotbarItem != null ? seedHotbarItem.ItemName : rackLabel;
    public FieldData ParentField => null;

    public bool CanInteract(HotbarItemSO equippedItem)
    {
        return seedHotbarItem != null && seedHotbarItem.IsSeed;
    }

    public float GetInteractionDuration(HotbarItemSO equippedItem)
    {
        return 0f;
    }

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        if (!CanInteract(equippedItem))
            return $"{rackLabel} (Unavailable)";

        if (equippedItem == seedHotbarItem)
            return $"{seedHotbarItem.ItemName} ({seedHotbarItem.AssociatedCrop.CropName}) — Equipped";

        return $"[LMB] Take {seedHotbarItem.ItemName} ({seedHotbarItem.AssociatedCrop.CropName})";
    }

    public void Interact(InteractionContext context)
    {
        if (!CanInteract(context.EquippedItem) || HotbarManager.Instance == null)
            return;

        HotbarManager.Instance.EquipSeedFromRack(seedHotbarItem);
    }
}
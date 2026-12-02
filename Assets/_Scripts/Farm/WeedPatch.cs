using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeedPatch : MonoBehaviour, IInteractable
{
    private FieldData parentField;
    private float removalDuration = 0.8f;

    public string TargetName => "Weed Patch";
    public FieldData ParentField => parentField;

    public void Initialize(FieldData field, float duration)
    {
        parentField = field;
        removalDuration = duration;
    }

    public bool CanInteract(HotbarItemSO equippedItem)
    {
        return parentField != null && equippedItem != null && equippedItem.ToolType == ToolType.HandHoe;
    }

    public float GetInteractionDuration(HotbarItemSO equippedItem)
    {
        return CanInteract(equippedItem) ? removalDuration : 0f;
    }

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        string fieldLabel = parentField != null ? parentField.FieldName : "Field";

        if (equippedItem != null && equippedItem.ToolType == ToolType.HandHoe)
            return $"[Hold LMB] Clear Weed Patch ({fieldLabel})";

        return $"Weed Patch ({fieldLabel}) — Equip Hand Hoe to remove";
    }

    public void Interact(InteractionContext context)
    {
        if (!CanInteract(context.EquippedItem))
            return;

        parentField.RemoveWeedPatch(this);
    }
}
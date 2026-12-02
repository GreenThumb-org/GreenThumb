using UnityEngine;

public class CropInspectTarget : MonoBehaviour, IInteractable
{
    private FieldData parentField;

    public string TargetName => parentField != null ? parentField.CropType : name;
    public FieldData ParentField => parentField;

    public void Initialize(FieldData field)
    {
        parentField = field;
    }

    public bool CanInteract(HotbarItemSO equippedItem)
    {
        return parentField != null && parentField.CanInteract(equippedItem);
    }

    public float GetInteractionDuration(HotbarItemSO equippedItem)
    {
        return parentField != null ? parentField.GetInteractionDuration(equippedItem) : 0f;
    }

    public string GetPrompt(HotbarItemSO equippedItem)
    {
        return parentField != null ? parentField.GetPrompt(equippedItem) : string.Empty;
    }

    public void Interact(InteractionContext context)
    {
        if (parentField == null)
            return;

        InteractionContext forwardedContext = new InteractionContext(
            parentField,
            parentField,
            context.EquippedItem,
            context.HitPoint,
            context.HitNormal
        );

        parentField.Interact(forwardedContext);
    }
}
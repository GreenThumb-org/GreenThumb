using TMPro;
using UnityEngine;

public class TestCropBillboard : MonoBehaviour
{
    private TMP_Text labelText;
    private FieldData fieldData;
    private Transform cameraTransform;

    private void Start()
    {
        if (Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (fieldData == null)
            fieldData = GetComponentInParent<FieldData>();

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>();

        UpdateLabel();
    }

    public void Initialize(FieldData data)
    {
        fieldData = data;

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>();

        UpdateLabel();
    }

    private void Update()
    {
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (fieldData == null || labelText == null)
            return;

        if (!fieldData.HasActiveCrop)
        {
            labelText.text = fieldData.FieldName;
            labelText.color = Color.white;
            return;
        }

        switch (fieldData.MaturityStatus)
        {
            case HarvestWindowStatus.ApproachingMaturity:
                labelText.text = $"{fieldData.FieldName}: {fieldData.CropType}\n[NEARLY READY - {fieldData.GrowthProgress:F0}%]";
                labelText.color = new Color(1f, 0.85f, 0.25f);
                break;

            case HarvestWindowStatus.ReadyOptimal:
                labelText.text = $"{fieldData.FieldName}: {fieldData.CropType}\n[READY TO HARVEST]";
                labelText.color = new Color(0.35f, 1f, 0.45f);
                break;

            case HarvestWindowStatus.Overripe:
                labelText.text = $"{fieldData.FieldName}: {fieldData.CropType}\n[OVERRIPE - {fieldData.GrowthProgress:F0}%]";
                labelText.color = new Color(1f, 0.45f, 0.2f);
                break;

            default:
                labelText.text = $"{fieldData.FieldName}: {fieldData.CropType} ({fieldData.GrowthProgress:F0}%)";
                labelText.color = Color.white;
                break;
        }
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        Vector3 lookDirection = transform.position - cameraTransform.position;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(lookDirection);
    }
}
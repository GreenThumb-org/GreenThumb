using UnityEngine;

public class Field
{
    public SoilManager.SoilTypes SoilType;
    public float Moisture;
    public float Nitrogen;
    public float Phosphorus;
    public float Potasium;
    public float PHValue;
    public float Organicmatter;
    public float Compaction;
<<<<<<< HEAD
    public CropSO Crop;

    private float WaterLossFactor;
    private float WaterIntakeFactor;
    private float WaterIntakeThreshhold;
    private float SoilOrganicMatterFactor;
    private float SoilNutrientLeachingFactor;
    private float OrganicMatterDecompositionRate;
    private float PressureFactor;
    private float CompactionRegenerationRate;
=======
    
    private float WaterLossFactor;
    private float WaterIntakeFactor;
    private float WaterIntakeThreshhold;
>>>>>>> a576ff73eecf9756fa12abdd664987d52a63f1f0
    public Field(SoilManager.SoilTypes cSoilType, float cMoisture, float cNitrogen, float cPhosphorus, float cPotasium, float cPHValue, float cOrganicmatter, float cCompaction)
    {
        this.SoilType = cSoilType;
        this.Moisture = cMoisture;
        this.Nitrogen = cNitrogen;
        this.Phosphorus = cPhosphorus;
        this.Potasium = cPotasium;
        this.PHValue = cPHValue;
        this.Organicmatter = cOrganicmatter;
        this.Compaction = cCompaction;

        switch (this.SoilType)
        {
            case SoilManager.SoilTypes.Sand:
                this.WaterLossFactor = 0.9f;
                this.WaterIntakeFactor = 0.95f;
                this.WaterIntakeThreshhold = 25f;
<<<<<<< HEAD
                this.SoilOrganicMatterFactor = 0.75f;
                this.SoilNutrientLeachingFactor = 0.8f;
                this.OrganicMatterDecompositionRate = 0.001f;
                this.PressureFactor = 0.01f;
                this.CompactionRegenerationRate = 0.0001f;
            break;
            case SoilManager.SoilTypes.SandyLoam:
                this.SoilOrganicMatterFactor = 0.9f;
                this.SoilNutrientLeachingFactor = 0.6f;
            break;
            case SoilManager.SoilTypes.Loam:
                this.SoilOrganicMatterFactor = 1f;
                this.SoilNutrientLeachingFactor = 0.4f;
            break;
            case SoilManager.SoilTypes.ClayLoam:
                this.SoilOrganicMatterFactor = 0.9f;
                this.SoilNutrientLeachingFactor = 0.3f;
            break;
            case SoilManager.SoilTypes.Clay:
                this.SoilOrganicMatterFactor = 0.8f;
                this.SoilNutrientLeachingFactor = 0.2f;
=======
            break;
            case SoilManager.SoilTypes.SandyLoam:
            break;
            case SoilManager.SoilTypes.Loam:
            break;
            case SoilManager.SoilTypes.ClayLoam:
            break;
            case SoilManager.SoilTypes.Clay:
>>>>>>> a576ff73eecf9756fa12abdd664987d52a63f1f0
            break;
            default:
                this.WaterLossFactor = 0.5f;
                this.WaterIntakeFactor = 0.5f;
                this.WaterIntakeThreshhold = 20f;
<<<<<<< HEAD
                this.SoilOrganicMatterFactor = 0.85f;
                this.SoilNutrientLeachingFactor = 0.4f;
            break;
        }
    }
    public void ReactToWeather(float hoursElapsed = 1f)
    {
        CalculateMoisture();
        CalculateOrganicMatter(hoursElapsed);
        CalculatePH(hoursElapsed);
        CalculateCompaction(hoursElapsed);
        CalculateNitrogen(hoursElapsed);
        CalculatePhosphorus(hoursElapsed);
        CalculatePotassium(hoursElapsed);
=======
            break;
        }
    }
    public void ReactToWeather()
    {
        CalculateMoisture();
>>>>>>> a576ff73eecf9756fa12abdd664987d52a63f1f0
    }
    private void CalculateMoisture()
    {
        if(WeatherDataManager.Manager.CurrentDataPoint.precipitation > 0)
        {
            if(this.Moisture > this.WaterIntakeThreshhold)
            {
                this.Moisture += (WeatherDataManager.Manager.CurrentDataPoint.precipitation * 0f);
            }
            else
            {
                this.Moisture += (WeatherDataManager.Manager.CurrentDataPoint.precipitation * this.WaterIntakeFactor);
            }
        }
        else
        {
            float Waterlost = this.WaterLossFactor * (1f + (0.2f - 1f) * (1f - Mathf.Exp(-0.05f * WeatherDataManager.Manager.CurrentDataPoint.temprature)));
            if(Waterlost <= 0)
            {
                Waterlost = 0;
            }
            this.Moisture = this.Moisture * Waterlost;
        }
    }
<<<<<<< HEAD
    private void CalculateOrganicMatter(float hoursElapsed)
    {
        WeatherDataPoint weather = WeatherDataManager.Manager.CurrentDataPoint;
        float temperatureFactor = Mathf.Clamp01((weather.temprature + 5f) / 30f);
        float waterFactor = Mathf.Clamp01(1f - Mathf.Abs(this.Moisture - 60f) / 60f);
        float pHFactor = Mathf.Clamp01(1f - Mathf.Abs(this.PHValue - 6.5f) / 2.5f);
        float compactionFactor = 1f / Mathf.Max(1f, this.Compaction);
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float organicMatterInput = this.Crop != null
            ? (this.Crop.organicMatterInputPerHour + this.Crop.fertilizerOrganicMatterInputPerHour) * timeStep
            : 0f;
        float decomposition = OrganicMatterDecompositionRate
            * this.Organicmatter
            * temperatureFactor
            * waterFactor
            * pHFactor
            * this.SoilOrganicMatterFactor
            * compactionFactor
            * timeStep;

        this.Organicmatter = Mathf.Max(0f, this.Organicmatter + organicMatterInput - decomposition);
    }
    private void CalculatePH(float hoursElapsed)
    {
        const float neutralPH = 7f;
        const float rainAcidityFactor = 0.01f;
        const float nitrogenAcidityFactor = 0.0001f;
        const float organicMatterBufferingFactor = 0.02f;
        const float bufferingSpeed = 0.01f;

        WeatherDataPoint weather = WeatherDataManager.Manager.CurrentDataPoint;
        float organicMatterBuffering = Mathf.Max(0f, this.Organicmatter) * organicMatterBufferingFactor;
        float targetPH = neutralPH
            - rainAcidityFactor * Mathf.Max(0f, weather.precipitation)
            - nitrogenAcidityFactor * Mathf.Max(0f, this.Nitrogen)
            + organicMatterBuffering;
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float pHChange = (Mathf.Clamp(targetPH, 0f, 14f) - this.PHValue) * bufferingSpeed * timeStep;

        this.PHValue = Mathf.Clamp(this.PHValue + pHChange, 0f, 14f);
    }
    private void CalculateCompaction(float hoursElapsed)
    {
        float moistureFactor = Mathf.Clamp01(this.Moisture / 100f);
        float organicMatterFactor = Mathf.Clamp01(1f - Mathf.Max(0f, this.Organicmatter) / 10f);
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float compactionChange = Mathf.Max(0f, this.PressureFactor)
            * moistureFactor
            * organicMatterFactor
            - Mathf.Max(0f, this.CompactionRegenerationRate);

        this.Compaction = Mathf.Max(0f, this.Compaction + compactionChange * timeStep);
    }
    private void CalculateNitrogen(float hoursElapsed)
    {
        const float nitrogenLeachingPerMillimeter = 0.01f;
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float precipitation = Mathf.Max(0f, WeatherDataManager.Manager.CurrentDataPoint.precipitation);
        float currentNutrient = Mathf.Max(0f, this.Nitrogen);
        float input = this.Crop != null ? Mathf.Max(0f, this.Crop.nitrogenInputPerHour) * timeStep : 0f;
        float plantConsumption = this.Crop != null ? Mathf.Max(0f, this.Crop.NitrogenConsumptionPerHour) * timeStep : 0f;
        float leaching = Mathf.Min(currentNutrient, precipitation * nitrogenLeachingPerMillimeter * this.SoilNutrientLeachingFactor);

        this.Nitrogen = Mathf.Max(0f, currentNutrient + input - plantConsumption - leaching);
    }
    private void CalculatePhosphorus(float hoursElapsed)
    {
        const float phosphorusLeachingPerMillimeter = 0.002f;
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float precipitation = Mathf.Max(0f, WeatherDataManager.Manager.CurrentDataPoint.precipitation);
        float currentNutrient = Mathf.Max(0f, this.Phosphorus);
        float input = this.Crop != null ? Mathf.Max(0f, this.Crop.phosphorusInputPerHour) * timeStep : 0f;
        float plantConsumption = this.Crop != null ? Mathf.Max(0f, this.Crop.phosphorusConsumptionPerHour) * timeStep : 0f;
        float leaching = Mathf.Min(currentNutrient, precipitation * phosphorusLeachingPerMillimeter * this.SoilNutrientLeachingFactor);

        this.Phosphorus = Mathf.Max(0f, currentNutrient + input - plantConsumption - leaching);
    }
    private void CalculatePotassium(float hoursElapsed)
    {
        const float potassiumLeachingPerMillimeter = 0.008f;
        float timeStep = Mathf.Max(0f, hoursElapsed);
        float precipitation = Mathf.Max(0f, WeatherDataManager.Manager.CurrentDataPoint.precipitation);
        float currentNutrient = Mathf.Max(0f, this.Potasium);
        float input = this.Crop != null ? Mathf.Max(0f, this.Crop.potassiumInputPerHour) * timeStep : 0f;
        float plantConsumption = this.Crop != null ? Mathf.Max(0f, this.Crop.potassiumConsumptionPerHour) * timeStep : 0f;
        float leaching = Mathf.Min(currentNutrient, precipitation * potassiumLeachingPerMillimeter * this.SoilNutrientLeachingFactor);

        this.Potasium = Mathf.Max(0f, currentNutrient + input - plantConsumption - leaching);
    }
=======
>>>>>>> a576ff73eecf9756fa12abdd664987d52a63f1f0
    public void PrintFieldData()
    {
        Debug.Log("SoilType: " + SoilType);
        Debug.Log("Moisture: " + Moisture);
        Debug.Log("Nitrogen: " + Nitrogen);
        Debug.Log("Phosphorus: " + Phosphorus);
        Debug.Log("Potasium: " + Potasium);
        Debug.Log("PHValue: " + PHValue);
        Debug.Log("Organicmatter: " + Organicmatter);
        Debug.Log("Compaction: " + Compaction);
    }
}

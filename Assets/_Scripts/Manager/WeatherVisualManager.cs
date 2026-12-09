using UnityEngine;

public class WeatherVisualManager : MonoBehaviour
{
    private ParticleSystem _ParticleSystem;
    private ParticleSystem.MainModule mainParticlesystem;
    private ParticleSystem.EmissionModule emissionParticlesystem;

    public static WeatherVisualManager Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        Instance = this;
        transform.parent = null;
        DontDestroyOnLoad(Instance);
        _ParticleSystem = GameObject.FindGameObjectWithTag("RainSystem").GetComponent<ParticleSystem>();

        mainParticlesystem = _ParticleSystem.main;
        emissionParticlesystem = _ParticleSystem.emission;
        SetUpParticleSystem();
    }

    private void SetUpParticleSystem()
    {
        mainParticlesystem.startSpeed = 40;
        mainParticlesystem.startLifetime = 10;
        emissionParticlesystem.rateOverTime = 0;
    }
    public void UpdateParticleSystem()
    {
        float precipation = WeatherDataManager.Instance.CurrentDataPoint.precipitation;
        emissionParticlesystem.rateOverTime = precipation * 15;
    }
}

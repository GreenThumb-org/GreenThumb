using UnityEngine;

public class DayNightVisualizer : MonoBehaviour
{
    [SerializeField]
    private GameObject sun;

    [SerializeField]
    [Tooltip("Dauer eines kompletten Tages (360 Grad) in Sekunden")]
    private float dayLengthInSeconds = 120f;

    [SerializeField]
    [Tooltip("Himmelsrichtung (Y-Achse) für die Sonnenbahn")]
    private float azimuthY = 30f;

    public static DayNightVisualizer Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.parent = null;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (sun == null)
        {
            sun = GameObject.FindGameObjectWithTag("Sun");
        }
    }

    private void Update()
    {
        if (sun == null)
        {
            sun = GameObject.FindGameObjectWithTag("Sun");
            if (sun == null) return;
        }

        if (dayLengthInSeconds <= 0f) return;

        float degreesPerSecond = 360f / dayLengthInSeconds;
        sun.transform.Rotate(degreesPerSecond * Time.deltaTime, 0f, 0f, Space.World);
    }

    public void ProgressSun()
    {
        if (sun == null)
        {
            sun = GameObject.FindGameObjectWithTag("Sun");
            if (sun == null) return;
        }

        if (dayLengthInSeconds <= 0f) return;

        float degreesPerSecond = 360f / dayLengthInSeconds;
        sun.transform.Rotate(degreesPerSecond * Time.deltaTime, 0f, 0f, Space.World);
    }
}
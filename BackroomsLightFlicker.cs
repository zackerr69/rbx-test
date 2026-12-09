using UnityEngine;

[RequireComponent(typeof(Light))]
public class BackroomsLightFlicker : MonoBehaviour
{
    [SerializeField] private float noiseSpeed = 11f;
    [SerializeField] private float minorFlickerStrength = 0.12f;
    [SerializeField] private float blackoutChancePerSecond = 0.055f;
    [SerializeField] private Vector2 blackoutDuration = new Vector2(0.035f, 0.28f);

    private Light controlledLight;
    private float baseIntensity = 1.5f;
    private float noiseOffset;
    private float blackoutTimer;
    private float eventTimer;

    public void Configure(float offset, float intensity)
    {
        noiseOffset = offset;
        baseIntensity = intensity;
    }

    private void Awake()
    {
        controlledLight = GetComponent<Light>();

        if (controlledLight != null && baseIntensity <= 0f)
            baseIntensity = controlledLight.intensity;

        eventTimer = Random.Range(0.15f, 1.2f);
    }

    private void Update()
    {
        if (controlledLight == null)
            return;

        if (blackoutTimer > 0f)
        {
            blackoutTimer -= Time.deltaTime;
            controlledLight.intensity = 0f;
            return;
        }

        float noise = Mathf.PerlinNoise(noiseOffset, Time.time * noiseSpeed);

        float multiplier = Mathf.Lerp(
            1f - minorFlickerStrength,
            1f,
            noise);

        controlledLight.intensity = baseIntensity * multiplier;

        eventTimer -= Time.deltaTime;

        if (eventTimer <= 0f)
        {
            eventTimer = Random.Range(0.12f, 0.75f);

            if (Random.value < blackoutChancePerSecond * eventTimer)
            {
                blackoutTimer = Random.Range(
                    blackoutDuration.x,
                    blackoutDuration.y);
            }
        }
    }
}
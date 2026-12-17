using UnityEngine;

[RequireComponent(typeof(LightBehavior))]
public class FireLightFlicker : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] float intensityFlicker = 0.2f;
    [SerializeField, Range(0f, 1f)] float radiusFlicker = 0.06f;
    [SerializeField, Range(0f, 20f)] float speed = 6f;
    [SerializeField, Range(0f, 1f)] float jitter = 0.25f;

    LightBehavior targetLight;
    float baseIntensity;
    float baseRadius;
    float offset;

    void Awake()
    {
        targetLight = GetComponent<LightBehavior>();
        baseIntensity = targetLight.lightData.intensity;
        baseRadius = targetLight.lightData.radius;
        offset = Random.value * 100f;
    }

    void Update()
    {
        float t = Time.time * speed + offset;
        float slow = Mathf.PerlinNoise(t, 0.37f) * 2f - 1f;
        float fast = Mathf.PerlinNoise(t * 3.1f, 5.11f) * 2f - 1f;
        float flicker = Mathf.Lerp(slow, fast, jitter);

        targetLight.lightData.intensity = baseIntensity * (1f + flicker * intensityFlicker);
        targetLight.lightData.radius = baseRadius * (1f + flicker * radiusFlicker);
    }

    void OnDisable()
    {
        if (targetLight == null) return;
        targetLight.lightData.intensity = baseIntensity;
        targetLight.lightData.radius = baseRadius;
    }
}

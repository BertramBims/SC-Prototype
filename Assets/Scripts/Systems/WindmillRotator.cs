using UnityEngine;

/// <summary>
/// Turns the sails of a windmill (or any wheel: the watermill wheel works too).
///
/// Put it on the GameObject that holds the sails mesh (the "windmill" model from the Kenney pack).
/// The sails spin around their LOCAL axis, so rotate the parent however you like (to face another
/// direction) and the sails will keep turning correctly.
///
/// Optionally the speed breathes with a smooth "gust" noise, so the sails speed up and slow down a bit
/// instead of turning like a machine. Set Gust Strength to 0 for a perfectly constant speed.
/// </summary>
[DisallowMultipleComponent]
public class WindmillRotator : MonoBehaviour
{
    [Header("Rotation")]
    [Tooltip("Local axis the sails spin around. The Kenney windmill model is thin along X, so X is right for it.")]
    public Vector3 localAxis = Vector3.right;
    [Tooltip("Base speed in degrees per second. Use a negative value to spin the other way.")]
    public float degreesPerSecond = 24f;

    [Header("Wind Gusts")]
    [Tooltip("How much the wind changes the speed. 0 = constant speed, 0.5 = speed varies by +/- 50%.")]
    [Range(0f, 1f)] public float gustStrength = 0.35f;
    [Tooltip("How fast the gusts come and go (higher = more restless).")]
    public float gustSpeed = 0.15f;

    [Header("Start")]
    [Tooltip("Start at a random angle and gust phase, so several windmills do not turn in sync.")]
    public bool randomizeStart = true;

    private float _noiseOffset;

    private void Start()
    {
        // A different offset per windmill gives each one its own gust pattern.
        _noiseOffset = randomizeStart ? Random.Range(0f, 1000f) : 0f;

        if (randomizeStart)
        {
            transform.Rotate(localAxis.normalized, Random.Range(0f, 360f), Space.Self);
        }
    }

    private void Update()
    {
        float speed = degreesPerSecond;

        if (gustStrength > 0f)
        {
            // Perlin noise gives a smooth value in 0..1. Remap it to -1..1 and scale it by the gust strength.
            float noise = Mathf.PerlinNoise(_noiseOffset + Time.time * gustSpeed, 0.37f) * 2f - 1f;
            speed *= 1f + noise * gustStrength;
        }

        transform.Rotate(localAxis.normalized, speed * Time.deltaTime, Space.Self);
    }
}

using UnityEngine;

namespace StillCursed.Feel
{
    /// <summary>
    /// Shakes the camera inside its rig. Callers add "trauma" (0 to 1); the shake is trauma squared,
    /// so small hits barely register, big ones kick hard, and it always dies away smoothly.
    /// </summary>
    public sealed class CameraShake : MonoBehaviour
    {
        // Offsets the two axes into different parts of the noise, so they don't move together.
        private const float VerticalNoiseSeed = 37f;

        [Tooltip("The camera itself, a child of the rig. The rig keeps following the player.")]
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Furthest the view moves at full trauma, in metres.")]
        [SerializeField, Min(0f)] private float maxOffset = 0.4f;
        [Tooltip("How fast it jitters.")]
        [SerializeField, Min(0f)] private float frequency = 28f;
        [Tooltip("Trauma lost per second.")]
        [SerializeField, Min(0.1f)] private float recovery = 2.5f;

        private Vector3 restPosition;
        private float trauma;

        private void Start()
        {
            // Start, so the camera rig has already placed the camera.
            restPosition = cameraTransform.localPosition;
        }

        public void Add(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            // Unscaled: the shake keeps going through hit-stop, which is when it matters most.
            float time = Time.unscaledTime * frequency;
            float strength = maxOffset * trauma * trauma;
            float x = (Mathf.PerlinNoise(time, 0f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(VerticalNoiseSeed, time) - 0.5f) * 2f;

            cameraTransform.localPosition = restPosition + new Vector3(x, y, 0f) * strength;
            trauma = Mathf.MoveTowards(trauma, 0f, recovery * Time.unscaledDeltaTime);
        }
    }
}

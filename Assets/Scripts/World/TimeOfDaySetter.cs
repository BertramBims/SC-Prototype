using UnityEngine;

namespace StillCursed.World
{
    /// <summary>
    /// Applies the menu's day or night choice when the level loads: sets the clock, lifts the night
    /// light enough to play in, and switches on the lanterns and fires. Guards see the same either way.
    /// </summary>
    public sealed class TimeOfDaySetter : MonoBehaviour
    {
        [SerializeField] private DayNightCycleManager cycle;
        [Tooltip("Switched on only at night: lantern glows and fires.")]
        [SerializeField] private GameObject[] nightOnly;

        [Header("Night")]
        [Tooltip("0 = midnight, 0.5 = noon.")]
        [SerializeField, Range(0f, 1f)] private float nightTime = 0.02f;
        [SerializeField, Min(0f)] private float nightMoonIntensity = 0.55f;
        [Tooltip("Fill light at night. Brighter is easier to play, darker is moodier.")]
        [SerializeField] private Color nightAmbient = new Color(0.15f, 0.18f, 0.32f);

        private void Awake()
        {
            bool isNight = GameSettings.IsNight;
            for (int i = 0; i < nightOnly.Length; i++)
            {
                if (nightOnly[i] != null)
                {
                    nightOnly[i].SetActive(isNight);
                }
            }

            if (!isNight || cycle == null)
            {
                return;
            }

            cycle.timeOfDay = nightTime;
            cycle.maxMoonIntensity = nightMoonIntensity;

            // A flat gradient replaces the cycle's very dark night ambient. Only this instance changes.
            Gradient ambient = new Gradient();
            ambient.SetKeys(
                new[] { new GradientColorKey(nightAmbient, 0f), new GradientColorKey(nightAmbient, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            cycle.ambientColor = ambient;
        }
    }
}

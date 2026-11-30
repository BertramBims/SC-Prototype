using StillCursed.Enemies;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StillCursed.Feel
{
    /// <summary>
    /// The screen turns tense in combat: split colours, a slight lens bulge, hotter contrast and a
    /// red edge that beats like a heart. It starts with a jolt and drains away slowly.
    /// </summary>
    public sealed class CombatEffects : MonoBehaviour
    {
        // Above the stealth vignette, so combat wins when both are fading.
        private const float VolumePriority = 2f;

        [SerializeField] private CombatState combat;

        [Header("Fading (per second)")]
        [SerializeField, Min(0.1f)] private float fadeInSpeed = 5f;
        [SerializeField, Min(0.1f)] private float fadeOutSpeed = 0.6f;

        [Header("Heartbeat")]
        [Tooltip("Beats per second.")]
        [SerializeField, Min(0f)] private float beatRate = 1.8f;
        [Tooltip("How much the effect dips between beats.")]
        [SerializeField, Range(0f, 1f)] private float beatDepth = 0.3f;

        [Header("Look at full strength")]
        [SerializeField, Range(0f, 1f)] private float chromaticAberration = 0.6f;
        [Tooltip("Negative pinches the picture, positive bulges it.")]
        [SerializeField, Range(-1f, 1f)] private float lensDistortion = -0.18f;
        [SerializeField, Range(-100f, 100f)] private float contrast = 20f;
        [SerializeField, Range(-100f, 100f)] private float saturation = 14f;
        [SerializeField] private Color colorFilter = new Color(1f, 0.86f, 0.82f);
        [SerializeField] private Color vignetteColor = new Color(0.35f, 0f, 0f);
        [SerializeField, Range(0f, 1f)] private float vignetteIntensity = 0.42f;

        private Volume volume;
        private VolumeProfile profile;
        private float level;

        private void Awake()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<ChromaticAberration>().intensity.Override(chromaticAberration);
            profile.Add<LensDistortion>().intensity.Override(lensDistortion);

            ColorAdjustments colour = profile.Add<ColorAdjustments>();
            colour.contrast.Override(contrast);
            colour.saturation.Override(saturation);
            colour.colorFilter.Override(colorFilter);

            Vignette vignette = profile.Add<Vignette>();
            vignette.color.Override(vignetteColor);
            vignette.intensity.Override(vignetteIntensity);
            vignette.smoothness.Override(0.6f);

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = VolumePriority;
            volume.profile = profile;
            volume.weight = 0f;
        }

        private void OnDestroy()
        {
            Destroy(profile);
        }

        private void Update()
        {
            bool isInCombat = combat.IsInCombat;
            float speed = isInCombat ? fadeInSpeed : fadeOutSpeed;
            level = Mathf.MoveTowards(level, isInCombat ? 1f : 0f, speed * Time.unscaledDeltaTime);

            // A sharp peak once per beat: raising the sine to a high power narrows it.
            float wave = Mathf.Abs(Mathf.Sin(Time.unscaledTime * beatRate * Mathf.PI));
            float beat = wave * wave * wave * wave;
            volume.weight = level * (1f - beatDepth + beatDepth * beat);
        }
    }
}

using StillCursed.Enemies;
using StillCursed.Player;
using StillCursed.Stealth;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StillCursed.Feel
{
    /// <summary>
    /// Darkens the edges of the screen the more hidden the player is: crouching adds some, being
    /// concealed in a bush adds more. It blends its own post-processing volume over the scene's.
    /// </summary>
    public sealed class StealthVignette : MonoBehaviour
    {
        private const float VolumePriority = 1f;

        [Header("References")]
        [SerializeField] private PlayerCrouch crouch;
        [SerializeField] private PlayerConcealment concealment;
        [SerializeField] private PlayerMovement movement;
        [Tooltip("The effect clears during combat.")]
        [SerializeField] private CombatState combat;

        [Header("How stealthy (adds up to 1)")]
        [SerializeField, Range(0f, 1f)] private float crouchAmount = 0.45f;
        [SerializeField, Range(0f, 1f)] private float hiddenAmount = 0.45f;
        [Tooltip("Extra for keeping still while crouched or hidden.")]
        [SerializeField, Range(0f, 1f)] private float stillAmount = 0.1f;
        [Tooltip("Change per second, so it eases in and out.")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 2f;

        [Header("Look at full strength")]
        [SerializeField] private Color vignetteColor = new Color(0.01f, 0.02f, 0.07f);
        [SerializeField, Range(0f, 1f)] private float intensity = 0.52f;
        [SerializeField, Range(0.01f, 1f)] private float smoothness = 0.55f;
        [Tooltip("Below zero drains colour.")]
        [SerializeField, Range(-100f, 0f)] private float saturation = -22f;

        private Volume volume;
        private VolumeProfile profile;

        private void Awake()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();

            Vignette vignette = profile.Add<Vignette>();
            vignette.color.Override(vignetteColor);
            vignette.intensity.Override(intensity);
            vignette.smoothness.Override(smoothness);

            ColorAdjustments colour = profile.Add<ColorAdjustments>();
            colour.saturation.Override(saturation);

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
            volume.weight = Mathf.MoveTowards(volume.weight, GetStealthLevel(), fadeSpeed * Time.unscaledDeltaTime);
        }

        private float GetStealthLevel()
        {
            if (combat != null && combat.IsInCombat)
            {
                return 0f;
            }

            float level = 0f;
            if (crouch.IsCrouching)
            {
                level += crouchAmount;
            }

            if (concealment.IsHidden)
            {
                level += hiddenAmount;
            }

            if (level > 0f && !movement.IsMoving)
            {
                level += stillAmount;
            }

            return Mathf.Clamp01(level);
        }
    }
}

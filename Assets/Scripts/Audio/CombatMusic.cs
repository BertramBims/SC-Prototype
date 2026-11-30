using StillCursed.Enemies;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// The level's music: a sneaking track that plays while things are calm, crossfading to the
    /// combat track while CombatState says the guards are after the player.
    /// Uses unscaled time so slow motion won't stall the fades.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatMusic : MonoBehaviour
    {
        [Header("Combat (the clip on the AudioSource)")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.33f;
        [SerializeField, Min(0.01f)] private float fadeInTime = 0.4f;
        [SerializeField, Min(0.01f)] private float fadeOutTime = 3f;

        [Header("Sneaking")]
        [Tooltip("Plays whenever there's no combat. Leave empty for silence.")]
        [SerializeField] private AudioClip calmClip;
        [SerializeField, Range(0f, 1f)] private float calmVolume = 0.3f;
        [Tooltip("Seconds for the sneaking track to come back after combat.")]
        [SerializeField, Min(0.01f)] private float calmFadeInTime = 3f;

        [Tooltip("Optional: calm the music right away when the player is caught and respawns.")]
        [SerializeField] private PlayerRespawner respawner;

        // Remembered across level restarts, so the sneaking track carries on instead of starting over.
        private static float calmPlaybackTime;

        private AudioSource source;
        private AudioSource calmSource;
        private CombatState combat;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            Prepare(source);

            if (!TryGetComponent(out combat))
            {
                combat = gameObject.AddComponent<CombatState>();
            }

            if (calmClip != null)
            {
                calmSource = gameObject.AddComponent<AudioSource>();
                Prepare(calmSource);
                calmSource.clip = calmClip;
                calmSource.time = Mathf.Repeat(calmPlaybackTime, calmClip.length);
                calmSource.Play();
            }
        }

        private void OnEnable()
        {
            if (respawner != null)
            {
                respawner.Respawned += HandleRespawned;
            }
        }

        private void OnDisable()
        {
            if (respawner != null)
            {
                respawner.Respawned -= HandleRespawned;
            }
        }

        private void OnDestroy()
        {
            if (calmSource != null)
            {
                calmPlaybackTime = calmSource.time;
            }
        }

        private void Update()
        {
            bool isInCombat = combat.IsInCombat;

            if (isInCombat && !source.isPlaying)
            {
                source.Play();
            }

            Fade(source, isInCombat ? volume : 0f, volume, isInCombat ? fadeInTime : fadeOutTime);

            if (!isInCombat && source.isPlaying && source.volume <= 0f)
            {
                source.Stop();
            }

            if (calmSource != null)
            {
                // Ducks out as fast as combat comes in, and returns slowly.
                Fade(calmSource, isInCombat ? 0f : calmVolume, calmVolume, isInCombat ? fadeInTime : calmFadeInTime);
            }
        }

        private static void Prepare(AudioSource audioSource)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0f;
        }

        private static void Fade(AudioSource audioSource, float target, float fullVolume, float fadeTime)
        {
            float step = fullVolume / fadeTime * Time.unscaledDeltaTime;
            audioSource.volume = Mathf.MoveTowards(audioSource.volume, target, step);
        }

        private void HandleRespawned()
        {
            combat.Calm();
        }

        // Static fields survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            calmPlaybackTime = 0f;
        }
    }
}

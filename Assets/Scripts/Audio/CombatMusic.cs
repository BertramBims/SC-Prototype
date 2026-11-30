using StillCursed.Enemies;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// The level's music: a sneaking track that plays while things are calm, crossfading to the
    /// combat track while CombatState says the guards are after the player.
    /// Both tracks always play and only their volumes change, so a fight joins the combat track
    /// wherever it has got to instead of hearing the same opening every time.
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

        // Remembered across level restarts, so both tracks carry on instead of starting over.
        private static float calmPlaybackTime;
        private static float combatPlaybackTime;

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

            // Starts muted and never stops: its position keeps moving while nobody can hear it.
            PlayFrom(source, combatPlaybackTime);

            if (calmClip != null)
            {
                calmSource = gameObject.AddComponent<AudioSource>();
                Prepare(calmSource);
                calmSource.clip = calmClip;
                PlayFrom(calmSource, calmPlaybackTime);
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

        private void Update()
        {
            RememberPlaybackTimes();

            bool isInCombat = combat.IsInCombat;

            Fade(source, isInCombat ? volume : 0f, volume, isInCombat ? fadeInTime : fadeOutTime);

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

        // Saved every frame, not in OnDestroy: Unity has already stopped the sources by then,
        // so their time would read 0.
        private void RememberPlaybackTimes()
        {
            combatPlaybackTime = source.time;

            if (calmSource != null)
            {
                calmPlaybackTime = calmSource.time;
            }
        }

        private static void PlayFrom(AudioSource audioSource, float time)
        {
            if (audioSource.clip == null)
            {
                return;
            }

            audioSource.time = Mathf.Repeat(time, audioSource.clip.length);
            audioSource.Play();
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
            combatPlaybackTime = 0f;
        }
    }
}

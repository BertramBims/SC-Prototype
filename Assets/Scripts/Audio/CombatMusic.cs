using StillCursed.Enemies;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// Fades the combat track in while any guard is Alert, holds it while they hunt for the player,
    /// and fades it out once things calm down. Uses unscaled time so slow motion won't stall the fade.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class CombatMusic : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [SerializeField, Min(0.01f)] private float fadeInTime = 0.4f;
        [SerializeField, Min(0.01f)] private float fadeOutTime = 3f;
        [Tooltip("Seconds the music keeps playing after the last guard stops being Alert.")]
        [SerializeField, Min(0f)] private float holdTime = 6f;
        [Tooltip("Optional: calm the music right away when the player is caught and respawns.")]
        [SerializeField] private PlayerRespawner respawner;

        private AudioSource source;
        private GuardBrain[] guards;
        private float holdUntil = float.NegativeInfinity;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        private void Start()
        {
            // Once, at scene start. Guards spawned later would need to register themselves.
            guards = FindObjectsByType<GuardBrain>(FindObjectsSortMode.None);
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
            if (IsAnyGuardInState(GuardState.Alert))
            {
                holdUntil = Time.unscaledTime + holdTime;
            }

            bool isSearching = source.isPlaying && IsAnyGuardInState(GuardState.Search);
            bool shouldPlay = Time.unscaledTime < holdUntil || isSearching;
            Fade(shouldPlay);
        }

        // Downed guards have their brain switched off, so they no longer count.
        private bool IsAnyGuardInState(GuardState state)
        {
            for (int i = 0; i < guards.Length; i++)
            {
                if (guards[i].isActiveAndEnabled && guards[i].State == state)
                {
                    return true;
                }
            }

            return false;
        }

        private void Fade(bool shouldPlay)
        {
            if (shouldPlay && !source.isPlaying)
            {
                source.Play();
            }

            float target = shouldPlay ? volume : 0f;
            float fadeTime = shouldPlay ? fadeInTime : fadeOutTime;
            source.volume = Mathf.MoveTowards(source.volume, target, volume / fadeTime * Time.unscaledDeltaTime);

            if (!shouldPlay && source.isPlaying && source.volume <= 0f)
            {
                source.Stop();
            }
        }

        private void HandleRespawned()
        {
            holdUntil = float.NegativeInfinity;
        }
    }
}

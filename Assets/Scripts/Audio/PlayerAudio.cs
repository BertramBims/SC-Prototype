using StillCursed.Player;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// The player's sounds. Only listens to gameplay events; an empty cue is simply silent.
    /// Footsteps follow the noise events, so what you hear matches what guards can hear.
    /// </summary>
    [RequireComponent(typeof(PlayerNoiseEmitter))]
    [RequireComponent(typeof(PlayerCrouch))]
    [RequireComponent(typeof(PlayerDash))]
    [RequireComponent(typeof(PlayerRanged))]
    [RequireComponent(typeof(PlayerRespawner))]
    public sealed class PlayerAudio : MonoBehaviour
    {
        [Header("Cues")]
        [SerializeField] private SoundCue footstep;
        [SerializeField] private SoundCue dashStart;
        [SerializeField] private SoundCue shot;
        [SerializeField] private SoundCue caught;

        [Header("Mix")]
        [SerializeField, Range(0f, 1f)] private float crouchFootstepVolume = 0.3f;

        private PlayerNoiseEmitter noiseEmitter;
        private PlayerCrouch crouch;
        private PlayerDash dash;
        private PlayerRanged ranged;
        private PlayerRespawner respawner;
        private AudioSource footstepSource;
        private AudioSource actionSource;

        private void Awake()
        {
            noiseEmitter = GetComponent<PlayerNoiseEmitter>();
            crouch = GetComponent<PlayerCrouch>();
            dash = GetComponent<PlayerDash>();
            ranged = GetComponent<PlayerRanged>();
            respawner = GetComponent<PlayerRespawner>();

            footstepSource = SoundCue.CreateSource(gameObject);
            actionSource = SoundCue.CreateSource(gameObject);
        }

        private void OnEnable()
        {
            noiseEmitter.NoiseEmitted += HandleNoise;
            dash.DashStarted += HandleDash;
            ranged.Fired += HandleFired;
            respawner.Respawned += HandleRespawned;
        }

        private void OnDisable()
        {
            noiseEmitter.NoiseEmitted -= HandleNoise;
            dash.DashStarted -= HandleDash;
            ranged.Fired -= HandleFired;
            respawner.Respawned -= HandleRespawned;
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.Footstep || footstep == null)
            {
                return;
            }

            footstep.PlayOn(footstepSource, crouch.IsCrouching ? crouchFootstepVolume : 1f);
        }

        private void HandleDash()
        {
            Play(dashStart);
        }

        private void HandleFired()
        {
            Play(shot);
        }

        private void HandleRespawned()
        {
            Play(caught);
        }

        private void Play(SoundCue cue)
        {
            if (cue != null)
            {
                cue.PlayOn(actionSource);
            }
        }
    }
}

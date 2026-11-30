using System.Collections;
using StillCursed.Enemies;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// A guard's sounds: an armour loop that rises with walking speed (so you can hear one coming),
    /// a cue on spotting the player, and hit plus body-fall cues when downed.
    /// </summary>
    [RequireComponent(typeof(GuardBrain))]
    [RequireComponent(typeof(GuardMotor))]
    [RequireComponent(typeof(GuardKnockout))]
    public sealed class GuardAudio : MonoBehaviour
    {
        [Header("Cues")]
        [SerializeField] private SoundCue alerted;
        [SerializeField] private SoundCue hit;
        [SerializeField] private SoundCue bodyFall;
        [Tooltip("Seconds after the hit until the body lands. Match the death animation.")]
        [SerializeField, Min(0f)] private float bodyFallDelay = 0.9f;

        [Header("Movement loop")]
        [SerializeField] private AudioClip movementLoop;
        [SerializeField, Range(0f, 1f)] private float movementVolume = 0.5f;
        [Tooltip("Speed (m/s) at which the loop reaches full volume.")]
        [SerializeField, Min(0.1f)] private float fullVolumeSpeed = 3f;
        [Tooltip("How fast the loop fades, in volume per second.")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 3f;
        [SerializeField, Min(0.1f)] private float movementMinDistance = 3f;
        [SerializeField, Min(1f)] private float movementMaxDistance = 18f;

        private GuardBrain brain;
        private GuardMotor motor;
        private GuardKnockout knockout;
        private GuardBodySpotter bodySpotter;
        private AudioSource voiceSource;
        private AudioSource impactSource;
        private AudioSource movementSource;

        private void Awake()
        {
            brain = GetComponent<GuardBrain>();
            motor = GetComponent<GuardMotor>();
            knockout = GetComponent<GuardKnockout>();
            TryGetComponent(out bodySpotter);

            voiceSource = SoundCue.CreateSource(gameObject);
            impactSource = SoundCue.CreateSource(gameObject);

            if (movementLoop != null)
            {
                CreateMovementSource();
            }
        }

        private void OnEnable()
        {
            brain.StateChanged += HandleStateChanged;
            knockout.KnockedOut += HandleKnockedOut;
            if (bodySpotter != null)
            {
                bodySpotter.AlarmRaised += PlayAlerted;
            }
        }

        private void OnDisable()
        {
            brain.StateChanged -= HandleStateChanged;
            knockout.KnockedOut -= HandleKnockedOut;
            if (bodySpotter != null)
            {
                bodySpotter.AlarmRaised -= PlayAlerted;
            }
        }

        private void Update()
        {
            if (movementSource == null)
            {
                return;
            }

            // Frozen time (end screens) counts as standing still, and the fade must still run then.
            bool isStill = knockout.IsDown || Time.timeScale == 0f;
            float speed = isStill ? 0f : motor.Velocity.magnitude;
            float target = Mathf.Clamp01(speed / fullVolumeSpeed) * movementVolume;
            movementSource.volume = Mathf.MoveTowards(movementSource.volume, target, fadeSpeed * Time.unscaledDeltaTime);
        }

        private void CreateMovementSource()
        {
            movementSource = SoundCue.CreateSource(gameObject);
            movementSource.clip = movementLoop;
            movementSource.loop = true;
            movementSource.volume = 0f;
            movementSource.spatialBlend = 1f;
            movementSource.rolloffMode = AudioRolloffMode.Linear;
            movementSource.minDistance = movementMinDistance;
            movementSource.maxDistance = movementMaxDistance;
            // A random start point keeps several guards from clinking in unison.
            movementSource.time = Random.Range(0f, movementLoop.length);
            movementSource.Play();
        }

        private void HandleStateChanged(GuardState state)
        {
            if (state == GuardState.Alert)
            {
                PlayAlerted();
            }
        }

        private void PlayAlerted()
        {
            if (alerted != null)
            {
                alerted.PlayOn(voiceSource);
            }
        }

        private void HandleKnockedOut()
        {
            if (hit != null)
            {
                hit.PlayOn(impactSource);
            }

            if (bodyFall != null)
            {
                StartCoroutine(PlayBodyFall());
            }
        }

        private IEnumerator PlayBodyFall()
        {
            yield return new WaitForSeconds(bodyFallDelay);
            bodyFall.PlayOn(voiceSource);
        }
    }
}

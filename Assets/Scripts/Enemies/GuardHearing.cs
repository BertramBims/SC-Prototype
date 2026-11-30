using System;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The guard's ears. Listens to every noise event and, if it's within earshot,
    /// adds suspicion and a point of interest to GuardAwareness.
    /// Walls between the guard and the sound muffle it. Hearing alone never makes a guard certain.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    [RequireComponent(typeof(GuardAwareness))]
    public sealed class GuardHearing : MonoBehaviour
    {
        // Sounds are traced to a point slightly above the floor, so the floor itself doesn't muffle them.
        private const float NoiseTraceHeight = 0.5f;

        [Tooltip("What muffles soudn (walls, floors). The guard's and the source's own layers are removed automatically.")]
        [SerializeField] private LayerMask muffleLayers = ~0;

        public event Action<NoiseEvent> NoiseHeard;

        public Vector3 LastHeardPosition { get; private set; }

        private Guard guard;
        private GuardAwareness awareness;

        private void Awake()
        {
            guard = GetComponent<Guard>();
            awareness = GetComponent<GuardAwareness>();
        }

        private void OnEnable()
        {
            NoiseEvents.NoiseMade += HandleNoise;
        }

        private void OnDisable()
        {
            NoiseEvents.NoiseMade -= HandleNoise;
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Source == gameObject)
            {
                return;
            }

            GuardProfile profile = guard.Profile;
            float radius = noise.Radius * profile.HearingSensitivity;

            if (IsMuffled(noise))
            {
                radius *= profile.WallMuffling;
            }

            float distance = Vector3.Distance(transform.position, noise.Position);
            if (distance > radius)
            {
                return;
            }

            // Clouse sounds are more alarming than ones at the edge of earshot (half as much at the edge).
            float closeness = 1f - distance / radius;
            float suspicion = GetBaseSuspicion(noise.Kind) * Mathf.Lerp(0.5f, 1f, closeness);

            awareness.AddStimulus(suspicion, noise.Position, profile.MaxHearingAwareness);
            LastHeardPosition = noise.Position;
            NoiseHeard?.Invoke(noise);
        }

        private bool IsMuffled(NoiseEvent noise)
        {
            int mask = muffleLayers & ~(1 << gameObject.layer);
            if (noise.Source != null)
            {
                mask &= ~(1 << noise.Source.layer);
            }

            Vector3 ear = transform.position + Vector3.up * guard.Profile.EyeHeight;
            Vector3 soundPoint = noise.Position + Vector3.up * NoiseTraceHeight;
            return Physics.Linecast(ear, soundPoint, mask, QueryTriggerInteraction.Ignore);
        }

        private float GetBaseSuspicion(NoiseKind kind)
        {
            switch (kind)
            {
                case NoiseKind.Dash:
                    return guard.Profile.DashSuspicion;
                case NoiseKind.Alarm:
                    return guard.Profile.AlarmSuspicion;
                case NoiseKind.Distraction:
                case NoiseKind.BodyFall:
                    return guard.Profile.DistractionSuspicion;
                default:
                    return guard.Profile.FootstepSuspicion;
            }
        }
    }
}
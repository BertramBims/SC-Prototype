using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The awareness meter, 0 to 1. Seeing the target fills it, nothing happening drains it.
    /// It also remembers the point of interest: the last place something was seen (or heard, later).
    /// The brain reads IsSuspicious and IsFullyAware to change state.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    [RequireComponent(typeof(GuardVision))]
    public sealed class GuardAwareness : MonoBehaviour
    {
        public float Value { get; private set; }
        public bool IsSuspicious => Value >= guard.Profile.SuspiciousThreshold;
        public bool IsFullyAware => Value >= 1f;

        public Vector3 PointOfInterest { get; private set; }
        public bool HasPointOfInterest { get; private set; }

        /// <summary>When something was last seen or heard. The brain compares it to spot new stimuli.</summary>
        public float LastStimulusTime => lastStimulusTime;

        private Guard guard;
        private GuardVision vision;
        private float lastStimulusTime = float.NegativeInfinity;

        private void Awake()
        {
            guard = GetComponent<Guard>();
            vision = GetComponent<GuardVision>();
        }

        private void Update()
        {
            GuardProfile profile = guard.Profile;

            if (vision.CanSeeTarget)
            {
                // Visibility 1 fills the meter in secondsToAlertUpClose; worse visibility takes longer.
                float fillperSecond = vision.Visibility / profile.SecondsToAlertUpClose;
                Value = Mathf.Min(1f, Value + fillperSecond * Time.deltaTime);
                RegisterStimulus(vision.LastSeenPosition);
                return;
            }

            if (Time.time - lastStimulusTime >= profile.DrainDelay)
            {
                Value = Mathf.Max(0f, Value - profile.DrainPerSecond * Time.deltaTime);
            }
        }

        ///<summary>
        /// Add suspicion from something other than sight (a noise, a body, another guard).
        /// 'maxValue' caps how high this stimulus can push the meter, but never lowers it.
        /// </summary>
        public void AddStimulus(float amount, Vector3 position, float maxValue = 1f)
        {
            float raisedValue = Mathf.Min(Value + amount, maxValue);
            Value = Mathf.Max(Value, raisedValue);
            RegisterStimulus(position);
        }

        ///<summary>Lower the meter to at most 'value'. Used when an alerted guard loses the player.</summary>
        public void LowerTo(float value)
        {
            Value = Mathf.Min(Value, value);
        }

        ///<summary>"Must have been nothing." Back to fully calm.</summary>
        public void ResetAwareness()
        {
            Value = 0f;
            HasPointOfInterest = false;
        }

        private void RegisterStimulus(Vector3 position)
        {
            PointOfInterest = position;
            HasPointOfInterest = true;
            lastStimulusTime = Time.time;
        }
    }
}
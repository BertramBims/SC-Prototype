using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Tuning data for a type of guard. Create one with
    /// right-click -> Create -> Still Cursed -> Enemies -> Guard Profile.
    /// Tweak it in Play mode: changes to an asset are kept when you stop.
    /// </summary>
    [CreateAssetMenu(fileName = "GuardProfile", menuName = "Still Cursed/Enemies/Guard Profile")]
    public sealed class GuardProfile : ScriptableObject
    {
        [Header("Movement (m/s)")]
        [Tooltip("Walking speed on patrol, in m/s. Slower than the player, so you can follow.")]
        [SerializeField, Min(0f)] private float patrolSpeed = 1.8f;
        [Tooltip("Walking over to check something out.")]
        [SerializeField, Min(0f)] private float investigateSpeed = 2.2f;
        [Tooltip("Moving between search points.")]
        [SerializeField, Min(0f)] private float searchSpeed = 3f;
        [Tooltip("Running after the player. Below the player's speed = you can escape.")]
        [SerializeField, Min(0f)] private float chaseSpeed = 4f;
        [Tooltip("Turning speed when standing still, in degrees per second.")]
        [SerializeField, Min(0f)] private float turnSpeed = 240f;

        [Header("Vision")]
        [SerializeField, Min(0f)] private float viewDistance = 12f;
        [Tooltip("Full width of the vision cone, in degrees.")]
        [SerializeField, Range(1f, 360f)] private float viewAngle = 90f;
        [SerializeField, Min(0f)] private float eyeHeight = 1.6f;
        [Tooltip("Within this distance the guard notices you even outside the cone (slowly).")]
        [SerializeField, Min(0f)] private float peripheralRadius = 2f;
        [Tooltip("Within this distance hiding doesn't help: the guard sees you anyway.")]
        [SerializeField, Min(0f)] private float closeRange = 1.5f;
        [Tooltip("For how many seconds after seeing you, the guard still knows you're in a hiding place.")]
        [SerializeField, Min(0f)] private float hidingMemory = 5f;

        [Header("Hearing")]
        [Tooltip("Multiplies every noise's radius. 1 = normal ears, 0.5 = half deaf.")]
        [SerializeField, Min(0f)] private float hearingSensitivity = 1f;
        [Tooltip("Radius multiplier when a wall is between the guard and the sound.")]
        [SerializeField, Range(0f, 1f)] private float wallMuffling = 0.5f;
        [Tooltip("Suspicion added by one footstep heard up close (half as much at the edge of earshot).")]
        [SerializeField, Range(0f, 1f)] private float footstepSuspicion = 0.35f;
        [SerializeField, Range(0f, 1f)] private float dashSuspicion = 0.5f;
        [Tooltip("Suspicion added by hearing another guard shout.")]
        [SerializeField, Range(0f, 1f)] private float alarmSuspicion = 0.6f;
        [Tooltip("Suspicion added by a distraction (a missed bolt). Keep at least twice the Suspicious threshold, so it works even at the edge of earshot.")]
        [SerializeField, Range(0f, 1f)] private float distractionSuspicion = 0.65f;
        [Tooltip("Hearing alone can never push the meter past this. Only seeing you makes a guard certain.")]
        [SerializeField, Range(0f, 0.99f)] private float maxHearingAwareness = 0.9f;

        [Header("How visible the player is (multipliers,  1 = fully")]
        [Tooltip("Visibility at the edge of view distance. Up close it is always 1.")]
        [SerializeField, Range(0f, 1f)] private float farVisibility = 0.25f;
        [Tooltip("Visibility when only seen from the corner of the eye.")]
        [SerializeField, Range(0f, 1f)] private float peripheralVisibility = 0.3f;
        [SerializeField, Range(0f, 1f)] private float crouchVisibility = 0.6f;
        [Tooltip("Standing still is harder to notice than moving.")]
        [SerializeField, Range(0f, 1f)] private float stillVisibility = 0.7f;

        [Header("Awareness meter (0 to 1)")]
        [Tooltip("Seconds of full, close-up sight to go from 0 to Alert. Higher = more forgiving.")]
        [SerializeField, Min(0.0f)] private float secondsToAlertUpClose = 0.9f;
        [Tooltip("Meter level where the guard becomes Suspicious.")]
        [SerializeField, Range(0.01f, 0.99f)] private float suspiciousThreshold = 0.3f;
        [Tooltip("Seconds without seeing anything before the meter starts dropping.")]
        [SerializeField, Min(0f)] private float drainDelay = 1.5f;
        [SerializeField, Min(0f)] private float drainPerSecond = 0.25f;
        [Tooltip("When an alerted guard loses you, the meter drops to this and he searches as Suspicious.")]
        [SerializeField, Range(0f, 0.99f)] private float lostTargetAwareness = 0.7f;

        [Header("Reactions")]
        [Tooltip("Seconds a suspicious guard stares before walking over to check.")]
        [SerializeField, Min(0f)] private float reactionTime = 0.6f;
        [Tooltip("Seconds spent looking around at the spot before giving up.")]
        [SerializeField, Min(0f)] private float investigateWaitTime = 3f;
        [Tooltip("Distance at which an alerted guard catches the player.")]
        [SerializeField, Min(0.1f)] private float catchDistance = 1f;

        [Header("Alarm (shouting)")]
        [Tooltip("How far the shout carries. Walls muffle it like any other noise.")]
        [SerializeField, Min(0f)] private float shoutRadius = 15f;
        [Tooltip("Seconds between shouts while still seeing the player. 0 = shout only once.")]
        [SerializeField, Min(0f)] private float shoutInterval = 6f;

        [Header("Search")]
        [SerializeField, Min(0f)] private float searchRadius = 6f;
        [Tooltip("Random points checked around the last known position (after the position itself).")]
        [SerializeField, Min(0)] private int searchPointCount = 3;
        [Tooltip("Seconds spent looking around at each search point.")]
        [SerializeField, Min(0f)] private float searchLookTime = 2.5f;
        [Tooltip("Safety limit: give up the search after this many seconds, whatever happens.")]
        [SerializeField, Min(1f)] private float maxSearchDuration = 25f;

        [Header("Variation (makes guards feel less robotic)")]
        [Tooltip("Patrol wait times vary by up to this fraction. 0.2  = +/-20%.")]
        [SerializeField, Range(0f, 0.5f)] private float waitTimeVariation = 0.2f;
        [Tooltip("Glance left and right while standing still (patrol waits, investigating, searching).")]
        [SerializeField] private bool lookAroundEnabled;
        [Tooltip("How far to each side a glance can turn, in degrees.")]
        [SerializeField, Range(0f, 180f)] private float lookAroundAngle = 60f;
        [Tooltip("Average seconds between glances.")]
        [SerializeField, Min(0.1f)] private float lookAroundInterval = 1.5f;
        [Tooltip("Seconds the guard freezes when he first becomes Alert, before chasing. A tiny window to react.")]
        [SerializeField, Min(0f)] private float flinchDuration = 0.3f;

        public float PatrolSpeed => patrolSpeed;
        public float InvestigateSpeed => investigateSpeed;
        public float SearchSpeed => searchSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float TurnSpeed => turnSpeed;

        public float ViewDistance => viewDistance;
        public float ViewAngle => viewAngle;
        public float EyeHeight => eyeHeight;
        public float PeripheralRadius => peripheralRadius;
        public float CloseRange => closeRange;
        public float HidingMemory => hidingMemory;

        public float HearingSensitivity => hearingSensitivity;
        public float WallMuffling => wallMuffling;
        public float FootstepSuspicion => footstepSuspicion;
        public float DashSuspicion => dashSuspicion;
        public float AlarmSuspicion => alarmSuspicion;
        public float DistractionSuspicion => distractionSuspicion;
        public float MaxHearingAwareness => maxHearingAwareness;
        
        public float FarVisibility => farVisibility;
        public float PeripheralVisiblity => peripheralVisibility;
        public float CrouchVisibility => crouchVisibility;
        public float StilLVisibility => stillVisibility;

        public float SecondsToAlertUpClose => secondsToAlertUpClose;
        public float SuspiciousThreshold => suspiciousThreshold;
        public float DrainDelay => drainDelay;
        public float DrainPerSecond => drainPerSecond;
        public float LostTargetAwareness => lostTargetAwareness;

        public float ReactionTime => reactionTime;
        public float InvestigateWaitTime => investigateWaitTime;
        public float CatchDistance => catchDistance;

        public float ShoutRadius => shoutRadius;
        public float ShoutInterval => shoutInterval;

        public float SearchRadius => searchRadius;
        public int SearchPointCount => searchPointCount;
        public float SearchLookTime => searchLookTime;
        public float MaxSearchDuration => maxSearchDuration;

        public float WaitTimeVariation => waitTimeVariation;
        public bool LookAroundEnabled => lookAroundEnabled;
        public float LookAroundAngle => lookAroundAngle;
        public float LookAroundInterval => lookAroundInterval;
        public float FlinchDuration =>  flinchDuration;
    }
}
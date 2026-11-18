using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Tuning data for a type of guard. Create one with
    /// right-click -> Create -> Still Cursed -> Enemies -> Guard Profile.
    /// Tweak it in Play mode: changes to an asset are kept when you stop.
    /// </summary>
    [CreateAssetMenu(fileName = "GuardProfile", menuName = "Still Cursed/Enemies/Guard Profile")]
    public class GuardProfile : ScriptableObject
    {
        [Header("Movement (m/s)")]
        [Tooltip("Walking speed on patrol, in m/s. Slower than the player, so you can follow.")]
        [SerializeField, Min(0f)] private float patrolSpeed = 1.8f;
        [Tooltip("Walking over to check something out.")]
        [SerializeField, Min(0f)] private float investigateSpeed = 2.2f;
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

        public float PatrolSpeed => patrolSpeed;
        public float InvestigateSpeed => investigateSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float TurnSpeed => turnSpeed;

        public float ViewDistance => viewDistance;
        public float ViewAngle => viewAngle;
        public float EyeHeight => eyeHeight;
        public float PeripheralRadius => peripheralRadius;
        public float CloseRange => closeRange;
        public float HidingMemory => hidingMemory;
        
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
    }
}
using System;
using System.Collections;
using System.Collections.Generic;
using StillCursed.Combat;
using StillCursed.Stealth;
using UnityEngine;
using UnityEngine.AI;

namespace StillCursed.Enemies
{
    /// <summary>
    /// One hit downs the guard (no health system). Switches off senses, brain and movement and
    /// removes the collider so the body doesn't block anything. An animated model faces the shot and
    /// leaves the fall to GuardAnimator; a model without an Animator (the capsule) is tipped over here.
    /// </summary>
    [RequireComponent(typeof(GuardBrain))]
    [RequireComponent(typeof(GuardMotor))]
    [RequireComponent(typeof(GuardVision))]
    [RequireComponent(typeof(GuardAwareness))]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GuardKnockout : MonoBehaviour, IHittable
    {
        private const float FallAngle = 90f;
        // Where the middle of a fallen body is: behind the feet, just above the floor.
        private const float BodyOffset = 0.8f;
        private const float BodyHeight = 0.35f;

        private static readonly List<GuardKnockout> fallen = new List<GuardKnockout>();

        /// <summary>Every downed guard, so others can find bodies without searching the scene.</summary>
        public static IReadOnlyList<GuardKnockout> Fallen => fallen;

        [Header("Noise")]
        [Tooltip("How far the body hitting the floor can be heard. Walls muffle it.")]
        [SerializeField, Min(0f)] private float fallNoiseRadius = 7f;
        [Tooltip("Seconds from the hit until the body lands. Match the death animation.")]
        [SerializeField, Min(0f)] private float fallNoiseDelay = 0.9f;

        [Header("PLACEHOLDER fall (only used by models without an Animator)")]
        [SerializeField, Min(0.01f)] private float fallDuration = 0.35f;
        [Tooltip("How far the body is raised as it falls, so it rests on the floor instead of in it.")]
        [SerializeField, Min(0f)] private float restingHeight = 0.4f;

        /// <summary>Raised once, when the guard goes down. For animation, sound and hit feedback.</summary>
        public event Action KnockedOut;
        /// <summary>Raised when any guard goes down, for effects that watch all of them.</summary>
        public static event Action<GuardKnockout> AnyKnockedOut;

        /// <summary>The direction the hit that downed this guard was travelling.</summary>
        public Vector3 LastHitDirection { get; private set; }

        public bool IsDown { get; private set; }

        /// <summary>The point another guard has to see to notice this body.</summary>
        public Vector3 BodyPoint => hasAnimatedBody
            ? transform.position - transform.forward * BodyOffset + Vector3.up * BodyHeight
            : transform.TransformPoint(Vector3.up * BodyOffset);

        private GuardBrain brain;
        private GuardMotor motor;
        private GuardVision vision;
        private GuardAwareness awareness;
        private GuardHearing hearing;
        private NavMeshAgent agent;
        private Collider bodyCollider;
        private DetectionIndicator indicator;
        private bool hasAnimatedBody;

        private void Awake()
        {
            hasAnimatedBody = GetComponentInChildren<Animator>() != null;
            brain = GetComponent<GuardBrain>();
            motor = GetComponent<GuardMotor>();
            vision = GetComponent<GuardVision>();
            awareness = GetComponent<GuardAwareness>();
            agent = GetComponent<NavMeshAgent>();
            TryGetComponent(out hearing);
            TryGetComponent(out bodyCollider);
            indicator = GetComponentInChildren<DetectionIndicator>();
        }

        public void TakeHit(Vector3 hitDirection)
        {
            if (IsDown)
            {
                return;
            }

            IsDown = true;
            LastHitDirection = hitDirection;
            ShutDown();
            fallen.Add(this);
            KnockedOut?.Invoke();
            AnyKnockedOut?.Invoke(this);
            StartCoroutine(EmitFallNoise());

            if (hasAnimatedBody)
            {
                FaceShooter(hitDirection);
                return;
            }

            StartCoroutine(TipOver(hitDirection));
        }

        private void OnDestroy()
        {
            fallen.Remove(this);
        }

        // Static lists survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            fallen.Clear();
            AnyKnockedOut = null;
        }

        private IEnumerator EmitFallNoise()
        {
            yield return new WaitForSeconds(fallNoiseDelay);
            NoiseEvents.Emit(new NoiseEvent(transform.position, fallNoiseRadius, NoiseKind.BodyFall, gameObject));
        }

        // The death clip falls backwards, so facing the shot makes the body fall away from it.
        private void FaceShooter(Vector3 hitDirection)
        {
            Vector3 toShooter = new Vector3(-hitDirection.x, 0f, -hitDirection.z);
            if (toShooter != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(toShooter, Vector3.up);
            }
        }

        private void ShutDown()
        {
            // Brain first, so nothing gives the motor new orders while the rest switches off.
            brain.enabled = false;
            motor.Stop();
            motor.enabled = false;
            agent.enabled = false;

            vision.enabled = false;
            awareness.enabled = false;
            if (hearing != null)
            {
                hearing.enabled = false;
            }

            if (TryGetComponent(out GuardBodySpotter spotter))
            {
                spotter.enabled = false;
            }

            if (bodyCollider != null)
            {
                bodyCollider.enabled = false;
            }

            if (indicator != null)
            {
                indicator.gameObject.SetActive(false);
            }
        }

        // The pivot is at the feet, so rotating the root topples the guard away from the shot.
        private IEnumerator TipOver(Vector3 hitDirection)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, hitDirection).normalized;
            Quaternion startRotation = transform.rotation;
            Quaternion endRotation = Quaternion.AngleAxis(FallAngle, axis) * startRotation;
            Vector3 startPosition = transform.position;
            Vector3 endPosition = startPosition + Vector3.up * restingHeight;

            for (float elapsed = 0f; elapsed < fallDuration; elapsed += Time.deltaTime)
            {
                // Squared progress: starts slow and speeds up, like something falling.
                float progress = elapsed / fallDuration;
                float eased = progress * progress;
                transform.SetPositionAndRotation(
                    Vector3.Lerp(startPosition, endPosition, eased),
                    Quaternion.Slerp(startRotation, endRotation, eased));
                yield return null;
            }

            transform.SetPositionAndRotation(endPosition, endRotation);
        }
    }
}

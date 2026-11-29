using System;
using System.Collections;
using StillCursed.Combat;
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

        [Header("PLACEHOLDER fall (only used by models without an Animator)")]
        [SerializeField, Min(0.01f)] private float fallDuration = 0.35f;
        [Tooltip("How far the body is raised as it falls, so it rests on the floor instead of in it.")]
        [SerializeField, Min(0f)] private float restingHeight = 0.4f;

        /// <summary>Raised once, when the guard goes down. For animation, sound and hit feedback.</summary>
        public event Action KnockedOut;

        public bool IsDown { get; private set; }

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
            ShutDown();
            KnockedOut?.Invoke();

            if (hasAnimatedBody)
            {
                FaceShooter(hitDirection);
                return;
            }

            StartCoroutine(TipOver(hitDirection));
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

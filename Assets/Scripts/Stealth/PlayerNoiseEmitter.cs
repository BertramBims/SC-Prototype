using System;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// Turns the player's movement into noise events: one per footstep, one per dash.
    /// Footsteps are spaced by distance walked, so moving faster means more steps per second.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        [Header("Footsteps (distance between steps, m)")]
        [SerializeField, Min(0.1f)] private float walkStrideLength = 1.6f;
        [SerializeField, Min(0.1f)] private float crouchStrideLength = 1f;

        /// <summary>Raised for every noise this player makes. For footstep sounds, VFX or noise rings later.</summary>
        public event Action<NoiseEvent> NoiseEmitted;

        private PlayerMovement movement;
        private PlayerCrouch crouch;
        private PlayerDash dash;
        private float distanceSinceLastStep;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            TryGetComponent(out crouch);
            TryGetComponent(out dash);
        }

        private void OnEnable()
        {
            if (dash != null)
            {
                dash.DashStarted += HandleDashStarted;
            }
        }

        private void OnDisable()
        {
            if (dash != null)
            {
                dash.DashStarted -= HandleDashStarted;
            }
        }

        private void Update()
        {
            if (!movement.IsGrounded || !movement.IsMoving)
            {
                return;
            }

            // The dash makes its own, louder noise; no footsteps during it.
            if (dash != null && dash.IsDashing)
            {
                return;
            }

            distanceSinceLastStep += movement.CurrentSpeed * Time.deltaTime;

            bool isCrouching = crouch != null && crouch.IsCrouching;
            float strideLength = isCrouching ? crouchStrideLength : walkStrideLength;

            if (distanceSinceLastStep >= strideLength)
            {
                // Subtract instead of resetting to 0, so the leftover distance carries into the next stepe.
                distanceSinceLastStep -= strideLength;
                Emit(movement.CurrentNoiseRadius, NoiseKind.Footstep);
            }
        }

        private void HandleDashStarted()
        {
            Emit(dash.NoiseRadius, NoiseKind.Dash);
        }

        private void Emit(float  radius, NoiseKind kind)
        {
            NoiseEvent noise = new NoiseEvent(transform.position, radius, kind, gameObject);
            NoiseEvents.Emit(noise);
            NoiseEmitted?.Invoke(noise);
        }
    }
}
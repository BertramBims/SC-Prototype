using System;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// Walking, gravity and turning, done with a CharacterController.
    /// Moves relative to the camera rig's yaw so W always means "up the screen".
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        private const float MinInputSqrMagnitude = 0.0001f;
        private const float MovingSpeedThreshold = 0.1f;

        [Header("References")]
        [Tooltip("Its Y rotation defines 'forward' for input. Use the camera rig's yaw pivot. Leave empty to move in world space.")]
        [SerializeField] private Transform movementReference;

        [Header("Speeds (m/s)")]
        [SerializeField, Min(0f)] private float moveSpeed = 6f;
        [SerializeField, Min(0f)] private float crouchSpeed = 3f;

        [Header("Responsiveness")]
        [Tooltip("How quickly you reach target speed, in m/s^2. Higher feels snappier.")]
        [SerializeField, Min(0f)] private float acceleration = 40f;
        [Tooltip("How quickly you stop when you let go, in m/s^2.")]
        [SerializeField, Min(0f)] private float deceleration = 60f;
        [Tooltip("Turn speed in degrees per second.")]
        [SerializeField, Min(0f)] private float turnSpeed = 900f;

        [Header("Backpedalling (walking away from where you aim)")]
        [Tooltip("Speed multiplier while backpedalling. 1 = no slowdown.")]
        [SerializeField, Range(0.2f, 1f)] private float backpedalSpeedMultiplier = 0.55f;
        [Tooltip("How directly you must walk against your facing to count. -1 = straight back, 0 = sideways.")]
        [SerializeField, Range(-1f, 0f)] private float backpedalDot = -0.3f;

        [Header("Gravity")]
        [SerializeField] private float gravity = -25f;
        [Tooltip("Small constant push down while grounded, so isGrounded stays reliable on slopes and steps.")]
        [SerializeField] private float groundedStickVelocity = -2f;

        [Header("Noise radius in metres (enemy hearing reads this later)")]
        [SerializeField, Min(0f)] private float walkNoiseRadius = 6f;
        [SerializeField, Min(0f)] private float crouchWalkNoiseRadius = 1.5f;

        public event Action<PlayerMovementState> StateChanged;

        public PlayerMovementState State { get; private set; } = PlayerMovementState.Idle;
        public Vector3 HorizontalVelocity => horizontalVelocity;
        public float CurrentSpeed => horizontalVelocity.magnitude;
        public float MoveSpeed => moveSpeed;
        public bool IsGrounded => controller.isGrounded;
        public bool IsMoving => State == PlayerMovementState.Walking || State == PlayerMovementState.CrouchWalking;
        public float CurrentNoiseRadius => GetNoiseRadius(State);
        public bool IsBackpedalling { get; private set; }

        /// <summary>This frame's camera-relative input direction (length 0 to 1).</summary>
        public Vector3 InputDirection { get; private set; }

        private CharacterController controller;
        private PlayerInputReader input;
        private PlayerCrouch crouch;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        private bool hasVelocityOverride;
        private Vector3 velocityOverride;
        private bool hasFacingOverride;
        private Vector3 facingOverride;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            TryGetComponent(out crouch);
        }

        private void Update()
        {
            InputDirection = GetDesiredDirection();
            bool hasMoveInput = InputDirection.sqrMagnitude > MinInputSqrMagnitude;
            bool isCrouching = crouch != null && crouch.IsCrouching;

            if (hasVelocityOverride)
            {
                // Something else (a dash) is steering. No acceleration, no turning from input.
                horizontalVelocity = velocityOverride;
                IsBackpedalling = false;
            }
            else
            {
                IsBackpedalling = hasFacingOverride && hasMoveInput
                    && Vector3.Dot(InputDirection.normalized, facingOverride) < backpedalDot;

                float targetSpeed = isCrouching ? crouchSpeed : moveSpeed;
                if (IsBackpedalling)
                {
                    targetSpeed *= backpedalSpeedMultiplier;
                }

                UpdateHorizontalVelocity(InputDirection * targetSpeed, hasMoveInput);
                // A facing override (aiming) wins over the walking direction, so you can strafe.
                Vector3 facing = hasFacingOverride ? facingOverride : InputDirection;
                UpdateRotation(facing, hasFacingOverride || hasMoveInput);
            }
            
            UpdateVerticalVelocity();

            Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            CollisionFlags collissions = controller.Move(motion);

            // Only trust the real velocity when a wall stopped us. Touching the floor every frame
            // must not count, or tiny first-frame steps get swalloed and you never accelerate
            if ((collissions & CollisionFlags.Sides) != 0)
            {
                Vector3 actualVelocity = controller.velocity;
                horizontalVelocity = new Vector3(actualVelocity.x, 0f, actualVelocity.z);
            }

            UpdateState(isCrouching);
        }

        /// <summary>The camera rig calls this (or you drag it in) once the rig exists.</summary>
        public void SetMovementReference(Transform reference)
        {
            movementReference = reference;
        }

        /// <summary>Take over horizontal movement for this frame and the next ones, until cleared.</summary>
        public void SetVelocityOverride(Vector3 velocity)
        {
            hasVelocityOverride = true;
            velocityOverride = new Vector3(velocity.x, 0f, velocity.z);
        }

        /// <summary>Hand control back to input. Speed is capped so you don't skate after a dash.</summary>
        public void ClearVelocityOverride()
        {
            hasVelocityOverride = false;
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, moveSpeed);
        }

        /// <summary>Face a direction regardless of where you walk, until cleared. Used while aiming.</summary>
        public void SetFacingOverride(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < MinInputSqrMagnitude)
            {
                return;
            }

            hasFacingOverride = true;
            facingOverride = direction.normalized;
        }

        /// <summary>Go back to facing the walking direction.</summary>
        public void ClearFacingOverride()
        {
            hasFacingOverride = false;
        }

        private Vector3 GetDesiredDirection()
        {
            Vector2 move = input.MoveInput;
            Vector3 direction = new Vector3(move.x, 0f, move.y);

            if (movementReference != null)
            {
                // Only the yaw matters. Using the camera's full rotation would break at top-down,
                // where its forward points straight at the floor.
                Quaternion yaw = Quaternion.Euler(0f, movementReference.eulerAngles.y, 0f);
                direction = yaw * direction;
            }

            // Keeps diagonals from being faster, but lets a half-pushed stick walk slowly.
            return Vector3.ClampMagnitude(direction, 1f);
        }

        private void UpdateHorizontalVelocity(Vector3 targetVelocity, bool hasMoveInput)
        {
            float rate = hasMoveInput ? acceleration : deceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);
        }

        private void UpdateVerticalVelocity()
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickVelocity;
                return;
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        private void UpdateRotation(Vector3 desiredDirection, bool hasMoveInput)
        {
            if (!hasMoveInput)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        private void UpdateState(bool isCrouching)
        {
            bool isMoving = CurrentSpeed >= MovingSpeedThreshold;

            PlayerMovementState newState;
            if (isCrouching)
            {
                newState = isMoving ? PlayerMovementState.CrouchWalking : PlayerMovementState.CrouchIdle;
            }
            else
            {
                newState = isMoving ? PlayerMovementState.Walking : PlayerMovementState.Idle;
            }

            if (newState == State)
            {
                return;
            }

            State = newState;
            StateChanged?.Invoke(State);
        }

        private float GetNoiseRadius(PlayerMovementState state)
        {
            switch (state)
            {
                case PlayerMovementState.Walking:
                    return walkNoiseRadius;
                case PlayerMovementState.CrouchWalking:
                    return crouchWalkNoiseRadius;
                default:
                    return 0f;
            }
        }

        /// <summary>Kill all velocity. Used after teleporting (respawn).</summary>
        public void ResetMotion()
        {
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
        }

#if UNITY_EDITOR
        // Draws the current noise radius in the Scene view so you can tune it by eye.
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, CurrentNoiseRadius);
        }
#endif
    }
}

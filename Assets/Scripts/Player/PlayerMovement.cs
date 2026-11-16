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
        [SerializeField, Min(0f)] private float walkSpeed = 3.5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 6.5f;

        [Header("Responsiveness")]
        [Tooltip("How quickly you reach target speed, in m/s^2. Higher feels snappier.")]
        [SerializeField, Min(0f)] private float acceleration = 40f;
        [Tooltip("How quickly you stop when you let go, in m/s^2.")]
        [SerializeField, Min(0f)] private float deceleration = 60f;
        [Tooltip("Turn speed in degrees per second.")]
        [SerializeField, Min(0f)] private float turnSpeed = 900f;

        [Header("Gravity")]
        [SerializeField] private float gravity = -25f;
        [Tooltip("Small constant push down while grounded, so isGrounded stays reliable on slopes and steps.")]
        [SerializeField] private float groundedStickVelocity = -2f;

        [Header("Noise radius in metres (enemy hearing reads this later)")]
        [SerializeField, Min(0f)] private float walkNoiseRadius = 3f;

        public event Action<PlayerMovementState> StateChanged;

        public PlayerMovementState State { get; private set; } = PlayerMovementState.Idle;
        public Vector3 HorizontalVelocity => horizontalVelocity;
        public float CurrentSpeed => horizontalVelocity.magnitude;
        public float SprintSpeed => sprintSpeed;
        public bool IsGrounded => controller.isGrounded;
        public float CurrentNoiseRadius => GetNoiseRadius(State);

        private CharacterController controller;
        private PlayerInputReader input;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
        }

        private void Update()
        {
            Vector3 desiredDirection = GetDesiredDirection();
            bool hasMoveInput = desiredDirection.sqrMagnitude > MinInputSqrMagnitude;

            UpdateHorizontalVelocity(desiredDirection * walkSpeed, hasMoveInput);
            UpdateVerticalVelocity();
            UpdateRotation(desiredDirection, hasMoveInput);

            Vector3 motion = (horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime;
            controller.Move(motion);

            // Use what actually happened, so walking into a wall slides instead of "running in place".
            Vector3 actualVelocity = controller.velocity;
            horizontalVelocity = new Vector3(actualVelocity.x, 0f, actualVelocity.z);
        }

        /// <summary>The camera rig calls this (or you drag it in) once the rig exists.</summary>
        public void SetMovementReference(Transform reference)
        {
            movementReference = reference;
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

        private void UpdateState(bool isSprinting)
        {
            PlayerMovementState newState;
            if (CurrentSpeed < MovingSpeedThreshold)
            {
                newState = PlayerMovementState.Idle;
            }
            else
            {
                newState = PlayerMovementState.Walking;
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
                default:
                    return 0f;
            }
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

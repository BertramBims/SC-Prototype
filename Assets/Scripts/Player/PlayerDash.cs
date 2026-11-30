using System;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// A short, fixed-distance burst in the input direction (or facing, with no input).
    /// It never moves the CharacterController itself: it hands PlayerMovement a velocity
    /// override each frame, so collisions and gravity keep working as normal.
    /// </summary>
    /// Runs before PlayerMovement (order 0), so the override is set before the movement uses it this frame.
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerActionController))]
    public sealed class PlayerDash : MonoBehaviour
    {
        private const float MinDirectionSqrMagnitutde = 0.0001f;

        [Header("Dash")]
        [SerializeField, Min(0.1f)] private float dashDistance = 4.5f;
        [Tooltip("The dash roll animation is stretched or squeezed to fit this.")]
        [SerializeField, Min(0.01f)] private float dashDuration = 0.5f;
        [Tooltip("Share of the distance covered over time (both axes 0 to 1). Steep start, gentler end = fast burst that eases into a run.")]
        [SerializeField] private AnimationCurve distanceCurve = new AnimationCurve(new Keyframe(0f, 0f, 1.6f, 1.6f), new Keyframe(1f, 1f, 0.65f, 0.65f));
        [Tooltip("Seconds after a dash ends before you can dash again.")]
        [SerializeField, Min(0f)] private float cooldown = 0.4f;
        [SerializeField] private bool canDashInAir = false;

        [Header("Feel")]
        [Tooltip("A press this many seconds before the dash is ready still counts.")]
        [SerializeField, Min(0f)] private float inputBufferTime = 0.12f;

        [Header("Noise")]
        [Tooltip("How far the dash can be heard. The noise system uses this later.")]
        [SerializeField, Min(0f)] private float noiseRadius = 7f;

        public event Action DashStarted;
        public event Action DashEnded;

        public bool IsDashing => isDashing;
        public bool IsReady => Time.time >= cooldownEndTime;
        public float NoiseRadius => noiseRadius;
        public float Duration => dashDuration;

        private PlayerMovement movement;
        private PlayerInputReader input;
        private PlayerActionController actions;

        private bool isDashing;
        private Vector3 dashDirection;
        private float dashElapsed;
        private float cooldownEndTime;
        private float bufferedPressTime = float.NegativeInfinity;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            input = GetComponent<PlayerInputReader>();
            actions = GetComponent<PlayerActionController>();
        }

        private void OnEnable()
        {
            input.DashVaultPressed += HandleDashPressed;
        }

        private void OnDisable()
        {
            input.DashVaultPressed -= HandleDashPressed;

            if (isDashing)
            {
                EndDash();
            }
        }

        private void Update()
        {
            bool hasBufferedPress = Time.time - bufferedPressTime <= inputBufferTime;
            if (!isDashing && hasBufferedPress && TryStartDash())
            {
                bufferedPressTime = float.NegativeInfinity;
            }

            if (isDashing)
            {
                UpdateDash(Time.deltaTime);
            }
        }

        private void HandleDashPressed()
        {
            // Don't dash right here: remember the press, and Update tries it until the buffer runs out.
            bufferedPressTime = Time.time;
        }

        private bool TryStartDash()
        {
            if (!IsReady)
            {
                return false;
            }

            if (!canDashInAir && !movement.IsGrounded)
            {
                return false;
            }

            if (!actions.TryBegin(PlayerAction.Dashing))
            {
                return false;
            }

            Vector3 inputDirection = movement.InputDirection;
            dashDirection = inputDirection.sqrMagnitude > MinDirectionSqrMagnitutde
                ? inputDirection.normalized
                : transform.forward;

            // Snap to face the dash. A dash that turns gradually reads s a slide, not a burst.
            transform.rotation = Quaternion.LookRotation(dashDirection, Vector3.up);

            isDashing = true;
            dashElapsed = 0f;
            DashStarted?.Invoke();
            return true;
        }

        private void UpdateDash(float deltaTime)
        {
            // End one frame after the last step, so that final step's velocity actually gets used.
            if (dashElapsed >= dashDuration)
            {
                EndDash();
                return;
            }

            float previousProgress = EvaluateProgress(dashElapsed);
            dashElapsed = Mathf.Min(dashElapsed + deltaTime, dashDuration);
            float progress = EvaluateProgress(dashElapsed);

            // Distance for this frame divided by frame time = exact velocity, so the dash
            // covers the same distance eat 30 fps and at 300 fps.
            float distanceThisFrame = (progress - previousProgress) * dashDistance;
            Vector3 velocity = deltaTime > 0f ? dashDirection * (distanceThisFrame / deltaTime) : Vector3.zero;

            movement.SetVelocityOverride(velocity);
        }

        private float EvaluateProgress(float elapsed)
        {
            return Mathf.Clamp01(distanceCurve.Evaluate(elapsed / dashDuration));
        }

        private void EndDash()
        {
            isDashing = false;
            cooldownEndTime = Time.time + cooldown;
            movement.ClearVelocityOverride();
            actions.End(PlayerAction.Dashing);
            DashEnded?.Invoke();
        }
    }
}
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// Feeds the player's state into the Animator. It only reads gameplay scripts, never steers them.
    /// The model is whatever sits under the player: any humanoid rig with an Animator works, and
    /// with no Animator at all (the capsule) this script simply switches itself off.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerCrouch))]
    [RequireComponent(typeof(PlayerDash))]
    [RequireComponent(typeof(PlayerRanged))]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        private const int UpperBodyLayer = 1;
        private const float MovingSpeed = 0.1f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MoveRateId = Animator.StringToHash("MoveRate");
        private static readonly int IsCrouchingId = Animator.StringToHash("IsCrouching");
        private static readonly int DashId = Animator.StringToHash("Dash");
        private static readonly int ShootId = Animator.StringToHash("Shoot");

        [SerializeField] private RuntimeAnimatorController controller;

        [Header("Foot speed matching (m/s)")]
        [Tooltip("Ground speed the run clip looks right at. Moving faster plays it faster.")]
        [SerializeField, Min(0.1f)] private float runClipSpeed = 4.5f;
        [Tooltip("Ground speed the crouch-walk clip looks right at.")]
        [SerializeField, Min(0.1f)] private float crouchClipSpeed = 1.6f;
        [SerializeField, Min(1f)] private float maxPlaybackRate = 1.8f;
        [Tooltip("Moving this much against your facing (while aiming) plays the legs in reverse.")]
        [SerializeField, Range(-1f, 0f)] private float backpedalDot = -0.3f;

        [Header("Blending")]
        [SerializeField, Min(0f)] private float speedDampTime = 0.08f;
        [Tooltip("How fast the aim pose fades in and out, in layer weight per second.")]
        [SerializeField, Min(0.1f)] private float aimBlendSpeed = 10f;

        private Animator animator;
        private PlayerMovement movement;
        private PlayerCrouch crouch;
        private PlayerDash dash;
        private PlayerRanged ranged;
        private float aimWeight;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            crouch = GetComponent<PlayerCrouch>();
            dash = GetComponent<PlayerDash>();
            ranged = GetComponent<PlayerRanged>();
            animator = GetComponentInChildren<Animator>();

            if (animator == null || controller == null)
            {
                enabled = false;
                return;
            }

            // Set here so a freshly dropped-in model needs no setup. Movement belongs to PlayerMovement.
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            dash.DashStarted += HandleDashStarted;
            ranged.Fired += HandleFired;
        }

        private void OnDisable()
        {
            dash.DashStarted -= HandleDashStarted;
            ranged.Fired -= HandleFired;
        }

        // LateUpdate: movement has finished for this frame, so the values are current.
        private void LateUpdate()
        {
            UpdateLocomotion();
            UpdateAimLayer();
        }

        private void UpdateLocomotion()
        {
            float speed = movement.CurrentSpeed;
            float clipSpeed = crouch.IsCrouching ? crouchClipSpeed : runClipSpeed;
            float rate = Mathf.Clamp(speed / clipSpeed, 1f, maxPlaybackRate);

            bool isBackpedalling = speed > MovingSpeed
                && Vector3.Dot(movement.HorizontalVelocity.normalized, transform.forward) < backpedalDot;

            animator.SetFloat(SpeedId, speed, speedDampTime, Time.deltaTime);
            animator.SetFloat(MoveRateId, isBackpedalling ? -rate : rate);
            animator.SetBool(IsCrouchingId, crouch.IsCrouching);
        }

        private void UpdateAimLayer()
        {
            float target = ranged.IsAiming && !dash.IsDashing ? 1f : 0f;
            aimWeight = Mathf.MoveTowards(aimWeight, target, aimBlendSpeed * Time.deltaTime);
            animator.SetLayerWeight(UpperBodyLayer, aimWeight);
        }

        private void HandleDashStarted()
        {
            animator.SetTrigger(DashId);
        }

        private void HandleFired()
        {
            animator.SetTrigger(ShootId);
        }
    }
}

using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Feeds a guard's movement and knockout into the Animator. The model is whatever sits under
    /// the guard: any humanoid rig with an Animator works, and with none this switches itself off.
    /// </summary>
    [RequireComponent(typeof(GuardMotor))]
    [RequireComponent(typeof(GuardKnockout))]
    public sealed class GuardAnimator : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MoveRateId = Animator.StringToHash("MoveRate");
        private static readonly int DeathId = Animator.StringToHash("Death");

        [SerializeField] private RuntimeAnimatorController controller;

        [Header("Foot speed matching (m/s)")]
        [Tooltip("Ground speed the run clip looks right at. Moving faster plays it faster.")]
        [SerializeField, Min(0.1f)] private float runClipSpeed = 4.5f;
        [SerializeField, Min(1f)] private float maxPlaybackRate = 1.8f;
        [SerializeField, Min(0f)] private float speedDampTime = 0.1f;

        private Animator animator;
        private GuardMotor motor;
        private GuardKnockout knockout;

        private void Awake()
        {
            motor = GetComponent<GuardMotor>();
            knockout = GetComponent<GuardKnockout>();
            animator = GetComponentInChildren<Animator>();

            if (animator == null || controller == null)
            {
                enabled = false;
                return;
            }

            // Set here so a freshly dropped-in model needs no setup. The NavMeshAgent does the moving.
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            knockout.KnockedOut += HandleKnockedOut;
        }

        private void OnDisable()
        {
            knockout.KnockedOut -= HandleKnockedOut;
        }

        private void Update()
        {
            if (knockout.IsDown)
            {
                return;
            }

            float speed = motor.Velocity.magnitude;
            animator.SetFloat(SpeedId, speed, speedDampTime, Time.deltaTime);
            animator.SetFloat(MoveRateId, Mathf.Clamp(speed / runClipSpeed, 1f, maxPlaybackRate));
        }

        private void HandleKnockedOut()
        {
            animator.SetTrigger(DeathId);
        }
    }
}

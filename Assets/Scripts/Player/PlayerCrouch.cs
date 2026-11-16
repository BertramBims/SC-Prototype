using System;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// Toggle crouch. Owns the body's shape: shrinks the CharacterController while crouched
    /// and refuses to stand up if something is in the way overhead.
    /// Speed and noise are PlayerMovement's job; it reads IsCrouching from here.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerCrouch : MonoBehaviour
    {
        private const float MinCheckRadius = 0.01f;

        [Header("Height (m)")]
        [Tooltip("Capsule height while crouched. Standing height is read from the CharacterController.")]
        [SerializeField, Min(0.5f)] private float crouchHeight = 1.1f;
        [Tooltip("How fast the capsule shrinks or grows, in m/s.")]
        [SerializeField, Min(0.1f)] private float heightChangeSpeed = 6f;

        [Header("Standing up")]
        [Tooltip("Layers that can stop you standing up. The player's own layer is removed automatically.")]
        [SerializeField] private LayerMask standBlockingLayers = ~0;
        [Tooltip("Extra headroom needed above the standing capsule.")]
        [SerializeField, Min(0f)] private float ceeilingClearance = 0.05f;

        /// <summary>Raised with true when crouching stars, false when standing starts.</summary>
        public event Action<bool> CrouchChanged;

        /// <summary>Raised when the player tries to stand but there's no room (for a bump sound or animation).</summary>
        public event Action StandUpBlocked;

        public bool IsCrouching { get; private set; }
        public float CurrentHeight => currentHeight;

        private CharacterController controller;
        private PlayerInputReader input;
        private PlayerActionController actions;
        private float standingHeight;
        private float footOffset;
        private float currentHeight;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();

            TryGetComponent(out actions);

            standingHeight = controller.height;
            // Where the bottom of the capsule sits relative to the pivot. Usually 0 (pivot at the feet).
            footOffset = controller.center.y - standingHeight * 0.5f;
            currentHeight = standingHeight;

            // The capsule check would otherwise hit the player's own collider and never let you stand.
            standBlockingLayers &= ~(1 << gameObject.layer);
            if (gameObject.layer == 0)
            {
                Debug.LogWarning($"[{nameof(PlayerCrouch)}] The Player is on the Default layer, so Dedfault-layer ceilings can't block standing. Put the Player on its own layer.", this);
            }
        }

        private void OnEnable()
        {
            input.CrouchPressed += HandleCrouchPressed;
        }

        private void OnDisable()
        {
            input.CrouchPressed -= HandleCrouchPressed;
        }

        private void Update()
        {
            float targetHeight = IsCrouching ? crouchHeight : standingHeight;
            if (Mathf.Approximately(currentHeight, targetHeight))
            {
                return;
            }

            currentHeight = Mathf.MoveTowards(currentHeight, targetHeight, heightChangeSpeed * Time.deltaTime);
            ApplyHeight(currentHeight);
        }

        /// <summary>
        /// Crouch or stand. Public so other systems (vaults, hiding spots, cutscenes) can force it.
        /// Returns false if standing up was blockeed.
        /// </summary>
        public bool TrySetCrouching(bool shouldCrouch)
        {
            if (shouldCrouch == IsCrouching)
            {
                return true;
            }

            if (!shouldCrouch && !HasRoomToStand())
            {
                StandUpBlocked?.Invoke();
                return false;
            }

            IsCrouching = shouldCrouch;
            CrouchChanged?.Invoke(IsCrouching);
            return true;
        }

        private void HandleCrouchPressed()
        {
            // No changing posture in the middle of a dash, vault or takedown.
            if (actions != null && actions.IsBusy)
            {
                return;
            }

            TrySetCrouching(!IsCrouching);
        }

        private void ApplyHeight(float height)
        {
            // Shrink from the top: keep the feet planted by moving the centre down with the height.
            controller.height = height;
            Vector3 center = controller.center;
            center.y = footOffset + height * 0.5f;
            controller.center = center;
        }

        private bool HasRoomToStand()
        {
            //Slightly thinner than the real capsule, so a wall you're pressed against doesn't count as a ceiling.
            float checkRadius = Mathf.Max(MinCheckRadius, controller.radius - controller.skinWidth);
            Vector3 feet = transform.position + Vector3.up * footOffset;

            // Only check the headroom: from the top of the current capsule up to the standing top.
            Vector3 bottomSphere = feet + Vector3.up * (currentHeight - checkRadius);
            Vector3 topSphere = feet + Vector3.up * (currentHeight - checkRadius + ceeilingClearance);

            return !Physics.CheckCapsule(bottomSphere, topSphere, checkRadius, standBlockingLayers, QueryTriggerInteraction.Ignore);
        }
    }
}

using System;
using System.Collections.Generic;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// "Something guards can detect." Sits on the player and answers everything a guard needs:
    /// where to look (head and chest points), whetheer it's hidden, crouched or moving.
    /// Eveery active target registers itself in All, so guards never have to search the scene.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerConcealment))]
    public sealed class StealthTarget : MonoBehaviour
    {
        private const float ChestHeightFraction = 0.55f;

        private static readonly List<StealthTarget> all = new List<StealthTarget>();

        /// <summary>Every enabled target in the scene.</summary>
        public static IReadOnlyList<StealthTarget> All => all;

        [Tooltip("How far below the top of the capsule the head point sits, in metres.")]
        [SerializeField, Min(0f)] private float headOffsetFromTop = 0.15f;

        /// <summary>Raised when a guard catches this target.</summary>
        public event Action Caught;

        public bool IsHidden => concealment.IsHidden;
        public bool IsCrouching => crouch != null && crouch.IsCrouching;
        public bool IsMoving => movement != null && movement.IsMoving;
        public Vector3 Position => transform.position;

        /// <summary>Top of the body. Follows the capsule, so it drops when crouching.</summary>
        public Vector3 HeadPoint => GetCapsuleBottom() + Vector3.up * (controller.height - headOffsetFromTop);
        public Vector3 ChestPoint => GetCapsuleBottom() + Vector3.up * (controller.height * ChestHeightFraction);

        private CharacterController controller;
        private PlayerConcealment concealment;
        private PlayerCrouch crouch;
        private PlayerMovement movement;

        // Static fields survive between Play sessions when domain reload is turned off
        // (Enter Play Mode Options). This clears the list at the start of every session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            concealment = GetComponent<PlayerConcealment>();
            TryGetComponent(out crouch);
            TryGetComponent(out movement);
        }

        private void OnEnable()
        {
            all.Add(this);
        }

        private void OnDisable()
        {
            all.Remove(this);
        }

        /// <summary>Called by the guard that caught this target.</summary>
        public void NotifyCaught()
        {
            Caught?.Invoke();
        }

        private Vector3 GetCapsuleBottom()
        {
            Vector3 center = transform.TransformPoint(controller.center);
            return center - Vector3.up * (controller.height * 0.5f);
        }
    }
}

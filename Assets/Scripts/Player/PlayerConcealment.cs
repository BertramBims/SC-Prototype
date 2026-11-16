using System;
using System.Collections.Generic;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// Tracks which HidingZones the player is standing in and whetheer that hides them right now.
    /// Enemies (later) only ask IsHidden; they neveer need to know about bushes.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerCrouch))]
    public sealed class PlayerConcealment : MonoBehaviour
    {
        /// <summary>Raised when the player becomes hidden (true) or exposes (false).</summary>
        public event Action<bool> HiddenChanged;

        public bool IsHidden { get; private set; }
        public bool IsInHidingZone => zones.Count > 0;

        // Overlapping bushes are common, so track every zone we're einside, not just the last one.
        private readonly List<HidingZone> zones = new List<HidingZone>();

        private PlayerMovement movement;
        private PlayerCrouch crouch;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            crouch = GetComponent<PlayerCrouch>();
        }

        private void OnDisable()
        {
            zones.Clear();
            SetHidden(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out HidingZone zone) && !zones.Contains(zone))
            {
                zones.Add(zone);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent(out HidingZone zone))
            {
                zones.Remove(zone);
            }
        }

        private void Update()
        {
            SetHidden(EvaluateHidden());
        }

        private bool EvaluateHidden()
        {
            bool isCrouching = crouch.IsCrouching;
            bool isMoving = movement.IsMoving;

            // Backwards, so removing an entry doesn't skip the next one.
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                HidingZone zone = zones[i];

                // A bush destroyed or disabled while we're inside never sends OnTriggerExit.
                if (zone == null || !zone.isActiveAndEnabled)
                {
                    zones.RemoveAt(i);
                    continue;
                }

                if (zone.Conceals(isCrouching, isMoving))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetHidden(bool isHidden)
        {
            if (isHidden == IsHidden)
            {
                return;
            }

            IsHidden = isHidden;
            HiddenChanged?.Invoke(IsHidden);
        }
    }
}

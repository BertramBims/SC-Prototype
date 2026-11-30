using System;
using StillCursed.Combat;
using UnityEngine;
using UnityEngine.Pool;

namespace StillCursed.Player
{
    /// <summary>
    /// The player's bolt supply: how many are carried, and the shot ones lying around to pick up.
    /// Without this component, PlayerRanged shoots without limit.
    /// </summary>
    public sealed class PlayerAmmo : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxBolts = 5;
        [Tooltip("Left where a bolt lands, so it can be collected again.")]
        [SerializeField] private BoltPickup pickupPrefab;

        /// <summary>The number of carried bolts changed.</summary>
        public event Action Changed;
        /// <summary>The player tried to shoot with no bolts left.</summary>
        public event Action RanOut;

        public int Count { get; private set; }
        public int Max => maxBolts;
        public bool IsEmpty => Count <= 0;

        private ObjectPool<BoltPickup> pickups;

        private void Awake()
        {
            Count = maxBolts;

            if (pickupPrefab == null)
            {
                Debug.LogError($"[{nameof(PlayerAmmo)}] Pickup Prefab is not assigned.", this);
                return;
            }

            pickups = new ObjectPool<BoltPickup>(CreatePickup, ShowPickup, HidePickup, DestroyPickup, defaultCapacity: maxBolts);
        }

        public void Use()
        {
            if (IsEmpty)
            {
                return;
            }

            Count--;
            Changed?.Invoke();
        }

        /// <summary>Take one bolt back. False if already carrying the maximum.</summary>
        public bool TryAdd()
        {
            if (Count >= maxBolts)
            {
                return false;
            }

            Count++;
            Changed?.Invoke();
            return true;
        }

        public void ReportEmpty()
        {
            RanOut?.Invoke();
        }

        public void LeaveOnGround(Vector3 point, Vector3 flightDirection)
        {
            if (pickups != null)
            {
                pickups.Get().Place(point, flightDirection);
            }
        }

        private BoltPickup CreatePickup()
        {
            BoltPickup pickup = Instantiate(pickupPrefab);
            pickup.Collected += pickups.Release;
            return pickup;
        }

        private static void ShowPickup(BoltPickup pickup)
        {
            pickup.gameObject.SetActive(true);
        }

        private static void HidePickup(BoltPickup pickup)
        {
            pickup.gameObject.SetActive(false);
        }

        private static void DestroyPickup(BoltPickup pickup)
        {
            Destroy(pickup.gameObject);
        }
    }
}

using System;
using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Combat
{
    /// <summary>A landed bolt. Walking over it puts it back in the player's supply.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class BoltPickup : MonoBehaviour
    {
        [Tooltip("Seconds after landing before it can be collected, so you see it land.")]
        [SerializeField, Min(0f)] private float armDelay = 0.5f;
        [Tooltip("Height above the floor, so it doesn't sink into it.")]
        [SerializeField, Min(0f)] private float lift = 0.06f;

        /// <summary>Raised when collected, so its pool can take it back.</summary>
        public event Action<BoltPickup> Collected;

        private float armedTime;

        private void Reset()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        public void Place(Vector3 floorPoint, Vector3 flightDirection)
        {
            Vector3 flat = new Vector3(flightDirection.x, 0f, flightDirection.z);
            Quaternion rotation = flat != Vector3.zero ? Quaternion.LookRotation(flat, Vector3.up) : Quaternion.identity;
            transform.SetPositionAndRotation(floorPoint + Vector3.up * lift, rotation);
            armedTime = Time.time + armDelay;
        }

        // Stay rather than Enter: it still works for a player already standing on it when it arms.
        private void OnTriggerStay(Collider other)
        {
            if (Time.time < armedTime || !other.TryGetComponent(out PlayerAmmo ammo))
            {
                return;
            }

            if (ammo.TryAdd())
            {
                Collected?.Invoke(this);
            }
        }
    }
}

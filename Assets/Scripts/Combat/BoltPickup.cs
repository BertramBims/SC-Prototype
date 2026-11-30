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
        [Tooltip("Height above the floor, so grass doesn't cover it.")]
        [SerializeField, Min(0f)] private float lift = 0.45f;

        [Header("Look: it turns and bobs, to catch the eye")]
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField, Min(0f)] private float bobHeight = 0.07f;
        [SerializeField, Min(0f)] private float bobSpeed = 3f;

        /// <summary>Raised when collected, so its pool can take it back.</summary>
        public event Action<BoltPickup> Collected;

        private float armedTime;
        private Vector3 restPosition;

        private void Reset()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        public void Place(Vector3 floorPoint, Vector3 flightDirection)
        {
            Vector3 flat = new Vector3(flightDirection.x, 0f, flightDirection.z);
            Quaternion rotation = flat != Vector3.zero ? Quaternion.LookRotation(flat, Vector3.up) : Quaternion.identity;
            restPosition = floorPoint + Vector3.up * lift;
            transform.SetPositionAndRotation(restPosition, rotation);
            armedTime = Time.time + armDelay;
        }

        private void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = restPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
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

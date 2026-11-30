using StillCursed.Interaction;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Guards open closed doors they walk up to, using the same doors as the player.
    /// They leave them open: a clue that someone has been through.
    /// </summary>
    [RequireComponent(typeof(GuardMotor))]
    public sealed class GuardDoorUser : MonoBehaviour
    {
        private const float MovingSpeed = 0.1f;

        [SerializeField, Min(0.1f)] private float reach = 1.4f;
        [SerializeField, Min(0f)] private float reachHeight = 1f;
        [SerializeField, Min(0.02f)] private float checkInterval = 0.15f;

        private GuardMotor motor;
        private float nextCheckTime;

        private void Awake()
        {
            motor = GetComponent<GuardMotor>();
        }

        private void Update()
        {
            if (Time.time < nextCheckTime)
            {
                return;
            }

            nextCheckTime = Time.time + checkInterval;

            // A downed or standing guard opens nothing.
            if (!motor.enabled || motor.Velocity.sqrMagnitude < MovingSpeed * MovingSpeed)
            {
                return;
            }

            // Only doors ahead of the walking direction, not ones just passed.
            Vector3 ahead = transform.position + Vector3.up * reachHeight + motor.Velocity.normalized * (reach * 0.5f);
            if (Interactables.FindNearest(ahead, reach) is Door door)
            {
                door.Open(transform.position);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.AI;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The guard's body. A thin wrapper around NavMeshAgenet with three verbs:
    /// MoveTo, Stop and LookTowards. The brain decides; the motor only carries it out.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Guard))]
    public sealed class GuardMotor : MonoBehaviour
    {
        private const float ArrivalTolerance = 0.05f;
        private const float MinLookSqrMagnitude = 0.0001f;

        /// <summary>True once the current destination is reached (or there is none).</summary>
        public bool HasArrived
        {
            get
            {
                // The path is calculated over a few frames; until then we haven't arrived anywhere.
                if (agent.pathPending)
                {
                    return false;
                }

                if (!agent.hasPath)
                {
                    return true;
                }

                return agent.remainingDistance <= agent.stoppingDistance + ArrivalTolerance;
            }
        }

        public Vector3 Velocity => agent.velocity;

        private NavMeshAgent agent;
        private Guard guard;
        private bool hasLookDirection;
        private Vector3 lookDirection;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            guard = GetComponent<Guard>();
        }

        private void Update()
        {
            if (hasLookDirection)
            {
                RotateTowardsLookDirection();
            }
        }

        /// <summary>Walk to a point on the NavMesh. Returns false if no path could be started.</summary>
        public bool MoveTo(Vector3 destination, float speed)
        {
            // While walking, the agent faces where it's going by itself.
            hasLookDirection = false;
            agent.updateRotation = true;
            agent.speed = speed;
            agent.isStopped = false;

            bool hasPath = agent.SetDestination(destination);
            if (!hasPath)
            {
                Debug.LogWarning($"[{nameof(GuardMotor)}] '{name}' couldn't path to {destination}. Is the point on the NavMesh?", this);
            }

            return hasPath;
        }

        public void Stop()
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        /// <summary>Turn on the spot to face a direction (only the horizontal part is used).</summary>
        public void LookTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < MinLookSqrMagnitude)
            {
                return;
            }

            // Take rotation away from the agent, or it fights us and snaps back.
            agent.updateRotation = false;
            hasLookDirection = true;
            lookDirection = direction.normalized;
        }

        private void RotateTowardsLookDirection()
        {
            Quaternion targeteRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            float maxDegrees = guard.Profile.TurnSpeed * Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targeteRotation, maxDegrees);
        }
    }
}
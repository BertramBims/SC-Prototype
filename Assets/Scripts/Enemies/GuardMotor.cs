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
        private const int MaxRandomPointAttemps = 8;

        // "Stuck" arrival: within this distance and barely moving for StuckTime seconds counts as arrived.
        // Catches the cases where another guard stands on the spot, or the point is just out of reach.
        private const float StuckCloseEnoughDistance = 1f;
        private const float StuckMaxSpeed = 0.1f;
        private const float StuckTime = 0.75f;
        // How far from a random candidate we accept the nearest NavMesh point.
        private const float NavMeshSampleDistance = 1.5f;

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

                if (agent.remainingDistance <= agent.stoppingDistance + ArrivalTolerance)
                {
                    return true;
                }

                // Close but blocked (another guard on the spot, point just out of reach) also counts.
                return stuckTimer >= StuckTime;
            }
        }

        public Vector3 Velocity => agent.velocity;

        private NavMeshAgent agent;
        private Guard guard;
        private bool hasLookDirection;
        private Vector3 lookDirection;
        private float stuckTimer;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            guard = GetComponent<Guard>();
        }

        private void Update()
        {
            UpdateStuckTimer();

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
            stuckTimer = 0f;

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
            stuckTimer = 0f;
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

        /// <summary>
        /// A random walkable point within 'radius' of 'center'. Returns false if none was found
        /// (e.g. the area is mostly walls). Keeps NavMesh details out of the brain.
        /// </summary>
        public bool TryGetRandomPointNear(Vector3 center, float radius, out Vector3 point)
        {
            for (int attempt = 0; attempt < MaxRandomPointAttemps; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, NavMeshSampleDistance, agent.areaMask))
                {
                    point = hit.position;
                    return true;
                }
            }

            point = center;
            return false;
        }

        private void UpdateStuckTimer()
        {
            bool isTryingToMove = agent.hasPath && !agent.isStopped && !agent.pathPending;
            bool isNearDestination = isTryingToMove && agent.remainingDistance <= StuckCloseEnoughDistance;
            bool isBarelyMoving = agent.velocity.sqrMagnitude < StuckMaxSpeed * StuckMaxSpeed;

            if (isNearDestination && isBarelyMoving)
            {
                stuckTimer += Time.deltaTime;
            }
            else
            {
                stuckTimer = 0f;
            }
        }

        private void RotateTowardsLookDirection()
        {
            Quaternion targeteRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            float maxDegrees = guard.Profile.TurnSpeed * Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targeteRotation, maxDegrees);
        }

#if UNITY_EDITOR
        // Select a guard in Play mode to see his current path (white) and destination (magenta).
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || agent == null || !agent.hasPath)
            {
                return;
            }

            Vector3[] corners = agent.path.corners;
            Gizmos.color = Color.white;
            for (int i = 0; i < corners.Length - 1; i++)
            {
                Gizmos.DrawLine(corners[i], corners[i + 1]);
            }

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(agent.destination, 0.25f);
        }
#endif
    }
}
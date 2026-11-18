using System;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The guard's state machine. Reads the senses (vision, awareness), decides, and tells the motor.
    /// Patrol -> Suspicious (stare, then walk over and look) -> Alert (chase, catch).
    /// An alerted guard who loses you drops back to Suspicious at the last place he saw you.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    [RequireComponent(typeof(GuardMotor))]
    [RequireComponent(typeof(GuardVision))]
    [RequireComponent(typeof(GuardAwareness))]
    public sealed class GuardBrain : MonoBehaviour
    {
        // How often a chasing guard recalculates his path to the player, in seconds.
        private const float ChaseRepathInterval = 0.2f;

        [Tooltip("The route to walk. Leave empty for a guard who just stands still.")]
        [SerializeField] private PatrolRoute patrolRoute;

        public event Action<GuardState> StateChanged;

        public GuardState State { get; private set; } = GuardState.Patrol;

        private Guard guard;
        private GuardMotor motor;
        private GuardVision vision;
        private GuardAwareness awareness;

        // Patrol
        private int patrolIndex;
        private int patrolDirection = 1;
        private bool isWaitingAtPoint;
        private float waitEndTime;

        // Suspicious
        private float stareStartTime;
        private bool isWalkingToInvestigate;
        private bool isLookingAround;
        private float lookAroundEndTime;

        // Alert
        private float nextRepathTime;
        private bool isGoingToLastSeen;

        private bool HasPatrolRoute => patrolRoute != null && patrolRoute.Count > 0;

        private void Awake()
        {
            guard = GetComponent<Guard>();
            motor = GetComponent<GuardMotor>();
            vision = GetComponent<GuardVision>();
            awareness = GetComponent<GuardAwareness>();
        }

        private void Start()
        {
            // Start, not Awake: the agent has to be placed on the NavMesh before it can path anywhere.
            EnterPatrol();
        }

        private void Update()
        {
            switch (State)
            {
                case GuardState.Patrol:
                    UpdatePatrol();
                    break;
                case GuardState.Suspicious:
                    UpdateSuspicious();
                    break;
                case GuardState.Alert:
                    UpdateAlert();
                    break;
            }
        }

        // ---------- Patrol ----------

        private void EnterPatrol()
        {
            SetState(GuardState.Patrol);
            awareness.ResetAwareness();

            if(!HasPatrolRoute)
            {
                motor.Stop();
                return;
            }

            // Rejoin at the nearest point instead of walking back to point 0.
            patrolIndex = patrolRoute.GetClosestIndex(transform.position);
            GoToCurrentPatrolPoint();
        }

        private void UpdatePatrol()
        {
            if (awareness.IsSuspicious)
            {
                EnterSuspicious();
                return;
            }

            if (!HasPatrolRoute)
            {
                return;
            }

            if (isWaitingAtPoint)
            {
                if (Time.time >= waitEndTime)
                {
                    patrolIndex = patrolRoute.GetNextIndex(patrolIndex, ref patrolDirection);
                    GoToCurrentPatrolPoint();
                }

                return;
            }

            if (motor.HasArrived)
            {
                StartWaitingAtPoint();
            }
        }

        private void GoToCurrentPatrolPoint()
        {
            isWaitingAtPoint = false;

            Transform point = patrolRoute.GetPoint(patrolIndex).Point;
            if (point == null)
            {
                Debug.LogError($"[{nameof(GuardBrain)}] '{name}': patrol point {patrolIndex} is missing.", this);
                motor.Stop();
                return;
            }

            motor.MoveTo(point.position, guard.Profile.PatrolSpeed);
        }

        private void StartWaitingAtPoint()
        {
            PatrolRoute.PatrolPoint point = patrolRoute.GetPoint(patrolIndex);

            isWaitingAtPoint = true;
            waitEndTime = Time.time + point.WaitTime;
            motor.Stop();

            if (point.FacePointDirection && point.Point != null)
            {
                motor.LookTowards(point.Point.forward);
            }
        }

        // ---------- Suspicious ----------

        private void EnterSuspicious()
        {
            SetState(GuardState.Suspicious);
            StartStaring();
        }

        private void UpdateSuspicious()
        {
            if (awareness.IsFullyAware)
            {
                EnterAlert();
                return;
            }

            //  Still seeing something: stand and sate while the meter fills. Gives the player time to back off.
            if (vision.CanSeeTarget)
            {
                StartStaring();
                return;
            }

            if (isLookingAround)
            {
                if(Time.time >= lookAroundEndTime)
                {
                    EnterPatrol();
                }

                return;
            }

            if (isWalkingToInvestigate)
            {
                if (motor.HasArrived)
                {
                    isWalkingToInvestigate = false;
                    isLookingAround = true;
                    lookAroundEndTime = Time.time + guard.Profile.InvestigateWaitTime;
                }

                return;
            }

            // Staring: after the reaction time, walk over to check it out.
            if (Time.time - stareStartTime >= guard.Profile.ReactionTime)
            {
                isWalkingToInvestigate = true;
                motor.MoveTo(awareness.PointOfInterest, guard.Profile.InvestigateSpeed);
            }
        }

        private void StartStaring()
        {
            stareStartTime = Time.time;
            isWalkingToInvestigate = false;
            isLookingAround = false;

            motor.Stop();
            if(awareness.HasPointOfInterest)
            {
                motor.LookTowards(awareness.PointOfInterest - transform.position);
            }
        }

        // ---------- Alert ----------
        
        private void EnterAlert()
        {
            SetState(GuardState.Alert);
            nextRepathTime = 0f;
            isGoingToLastSeen = false;
        }

        private void UpdateAlert()
        {
            StealthTarget target = vision.VisibleTarget;

            if (vision.CanSeeTarget && target != null)
            {
                isGoingToLastSeen = false;

                float catchDistance = guard.Profile.CatchDistance;
                if((target.Position - transform.position).sqrMagnitude <= catchDistance * catchDistance)
                {
                    CatchTarget(target);
                    return;
                }

                // Re-pathing every frame is wasteful; five times a second looks identical.
                if (Time.time >= nextRepathTime)
                {
                    motor.MoveTo(target.Position, guard.Profile.ChaseSpeed);
                    nextRepathTime = Time.time + ChaseRepathInterval;
                }

                return;
            }

            // Lost sight: run to where we last them.
            if (!isGoingToLastSeen)
            {
                isGoingToLastSeen = true;
                motor.MoveTo(vision.LastSeenPosition, guard.Profile.ChaseSpeed);
                return;
            }

            if (motor.HasArrived)
            {
                // Not there. Calm down a bit and search the area as Suspicious.
                awareness.LowerTo(guard.Profile.LostTargetAwareness);
                EnterSuspicious();
            }
        }

        private void CatchTarget(StealthTarget target)
        {
            motor.Stop();
            target.NotifyCaught();
            EnterPatrol();
        }

        // ---------- Shared ----------

        private void SetState(GuardState newState)
        {
            if (newState == State)
            {
                return;
            }

            State = newState;
            StateChanged?.Invoke(State);
        }
    }
}
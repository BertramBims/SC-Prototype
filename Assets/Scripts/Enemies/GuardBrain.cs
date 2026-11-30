using System;
using StillCursed.Stealth;
using UnityEngine;
// Both system and UnityEngine have a class called random. This says which one we mean.
using Random = UnityEngine.Random;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The guard's state machine. Reads the senses (vision, hearing, awareness), decides, and tells the motor.
    ///
    ///   Patrol ─► Suspicious ─► Alert ─► Search ─► Return ─► Patrol
    ///                 │                    ▲          ▲
    ///                 └──(nothing found)───┼──────────┘
    ///   Hearing another guard's shout ─────┘ (straight to Search, never straight to Alert)
    ///
    /// Only seeing the player makes a guard Alert. Alert guards shout; guards who hear it come and Search.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    [RequireComponent(typeof(GuardMotor))]
    [RequireComponent(typeof(GuardVision))]
    [RequireComponent(typeof(GuardAwareness))]
    public sealed class GuardBrain : MonoBehaviour
    {
        // How often a chasing guard recalculates his path to the player, in seconds.
        private const float ChaseRepathInterval = 0.2f;
        // Glance timing is randomized by +/-25% around the profile's interval.
        private const float GlanceTimingVariation = 0.25f;

        [Tooltip("The route to walk. Leave empty for a guard who just stands still.")]
        [SerializeField] private PatrolRoute patrolRoute;

        public event Action<GuardState> StateChanged;

        public GuardState State { get; private set; } = GuardState.Patrol;

        private Guard guard;
        private GuardMotor motor;
        private GuardVision vision;
        private GuardAwareness awareness;
        private GuardHearing hearing;

        // Where a guard without a route stand, and goes back to.
        private Vector3 homePosition;
        private Vector3 homeForward;

        // Patrol
        private bool isAtPost;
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
        private float alertStartTime;
        private float nextRepathTime;
        private float nextShoutTime;
        private bool isGoingToLastSeen;

        // Search
        private Vector3 searchCenter;
        private int searchPointsLeft;
        private bool isMovingToSearchPoint;
        private float searchLookEndTime;
        private float searchEndTime;

        // Glancing around while standing still (patrol waits, investigating, searching)
        private Vector3 glanceBaseDirection;
        private float nextGlanceTime;

        // The newest stimulus the brain has already reacted to. Anything newer is "something new".
        private float handledStimulusTime = float.NegativeInfinity;

        private GuardProfile Profile => guard.Profile;
        private bool HasPatrolRoute => patrolRoute != null && patrolRoute.Count > 0;
        private bool HasNewStimulus => awareness.LastStimulusTime > handledStimulusTime;

        private void Awake()
        {
            guard = GetComponent<Guard>();
            motor = GetComponent<GuardMotor>();
            vision = GetComponent<GuardVision>();
            awareness = GetComponent<GuardAwareness>();

            // Optional: a deaf guard still works, he just never hears shouts.
            TryGetComponent(out hearing);

            homePosition = transform.position;
            homeForward = transform.forward;
        }

        private void OnEnable()
        {
            if (hearing != null)
            {
                hearing.NoiseHeard += HandleNoiseHeard;
            }
        }

        private void OnDisable()
        {
            if (hearing != null)
            {
                hearing.NoiseHeard -= HandleNoiseHeard;
            }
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
                case GuardState.Search:
                    UpdateSearch();
                    break;
                case GuardState.Return:
                    UpdateReturn();
                    break;
            }
        }

        /// <summary>
        /// A downed comrade was found: search around the body. Returns true if the guard also
        /// shouted for help, which only happens if he wasn't already searching.
        /// </summary>
        public bool ReportBody(Vector3 position)
        {
            // A guard who is chasing the player has more urgent business.
            if (!isActiveAndEnabled || State == GuardState.Alert)
            {
                return false;
            }

            bool shouldShout = State != GuardState.Search;
            // Raises the meter too: the "?" shows, and he's quicker to spot the player now.
            awareness.AddStimulus(Profile.AlarmSuspicion, position, Profile.MaxHearingAwareness);

            if (shouldShout)
            {
                Shout();
            }

            EnterSearch(position);
            return shouldShout;
        }

        private void HandleNoiseHeard(NoiseEvent noise)
        {
            // Another guard shouted. Come and search, unless we're already chasing.
            if (noise.Kind != NoiseKind.Alarm || State == GuardState.Alert)
            {
                return;
            }

            EnterSearch(noise.Position);
        }

        // ---------- Patrol ----------

        private void EnterPatrol()
        {
            SetState(GuardState.Patrol);
            awareness.ResetAwareness();

            if(!HasPatrolRoute)
            {
                GoToPost();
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
                UpdatePost();
                return;
            }

            if (isWaitingAtPoint)
            {
                UpdateGlancing();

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

        // A guard without a route stands at a post: where he was placed in the scene.
        private void GoToPost()
        {
            isAtPost = false;
            motor.MoveTo(homePosition, Profile.PatrolSpeed);
        }

        private void UpdatePost()
        {
            if (isAtPost)
            {
                UpdateGlancing();
                return;
            }

            if (motor.HasArrived)
            {
                isAtPost = true;
                motor.Stop();
                motor.LookTowards(homeForward);
                StartGlancing(homeForward);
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

            float variation = Profile.WaitTimeVariation;
            float waitTime = point.WaitTime * Random.Range(1f - variation, 1f + variation);

            isWaitingAtPoint = true;
            waitEndTime = Time.time + waitTime;
            motor.Stop();

            bool hasFacing = point.FacePointDirection && point.Point != null;
            Vector3 facing = hasFacing ? point.Point.forward : transform.forward;
            if (hasFacing)
            {
                motor.LookTowards(facing);
            }

            StartGlancing(facing);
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

            // Something new (a noise) since we last reacted: turn toward it and start over.
            if (HasNewStimulus)
            {
                StartStaring();
                return;
            }

            if (isLookingAround)
            {
                UpdateGlancing();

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
                    StartGlancing(transform.forward);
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
            handledStimulusTime = awareness.LastStimulusTime;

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
            alertStartTime = Time.time;
            nextRepathTime = 0f;
            isGoingToLastSeen = false;
            Shout();
        }

        private void UpdateAlert()
        {
            // The flinch: freeze for a split second on first sight, facing the player.
            if (Time.time - alertStartTime < Profile.FlinchDuration)
            {
                motor.Stop();
                if (vision.CanSeeTarget)
                {
                    motor.LookTowards(vision.LastSeenPosition - transform.position);
                }

                return;
            }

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

                // Keep calling for help while the chase goes on, so late arrivals hear it too.
                if (Profile.ShoutInterval > 0f && Time.time >= nextShoutTime)
                {
                    Shout();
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
                handledStimulusTime = awareness.LastStimulusTime;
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

        private void Shout()
        {
            NoiseEvents.Emit(new NoiseEvent(transform.position, Profile.ShoutRadius, NoiseKind.Alarm, gameObject));
            nextShoutTime = Time.time + Profile.ShoutInterval;
        }

        private void CatchTarget(StealthTarget target)
        {
            motor.Stop();
            target.NotifyCaught();
            EnterPatrol();
        }

        // ---------- Search ----------

        private void EnterSearch(Vector3 center)
        {
            SetState(GuardState.Search);
            handledStimulusTime = awareness.LastStimulusTime;
            searchCenter = center;
            searchPointsLeft = Profile.SearchPointCount;
            searchEndTime = Time.time + Profile.MaxSearchDuration;

            // First go to the spot itself; random points around it come after.
            GoToSearchPoint(center);
        }

        private void UpdateSearch()
        {
            if (awareness.IsFullyAware)
            {
                EnterAlert();
                return;
            }

            // A glimpse: stop and look while the meter fills.
            if (vision.CanSeeTarget)
            {
                isMovingToSearchPoint = false;
                motor.Stop();
                motor.LookTowards(vision.LastSeenPosition - transform.position);
                searchLookEndTime = Time.time + Profile.SearchLookTime;
                return;
            } 

            // Something new (a noise, or where we just glimpsed them): search there instead.
            if (HasNewStimulus)
            {
                handledStimulusTime = awareness.LastStimulusTime;
                searchCenter = awareness.PointOfInterest;
                searchPointsLeft = Profile.SearchPointCount;
                GoToSearchPoint(searchCenter);
                return;
            }

            if (Time.time >= searchEndTime)
            {
                EnterReturn();
                return;
            }

            if (isMovingToSearchPoint)
            {
                if (motor.HasArrived)
                {
                    isMovingToSearchPoint = false;
                    searchLookEndTime = Time.time + Profile.SearchLookTime;
                    StartGlancing(transform.forward);
                }

                return;
            }

            UpdateGlancing();

            if (Time.time < searchLookEndTime)
            {
                return;
            }

            if (searchPointsLeft <= 0)
            {
                EnterReturn();
                return;
            }

            searchPointsLeft--;
            if(motor.TryGetRandomPointNear(searchCenter, Profile.SearchRadius, out Vector3 nextPoint))
            {
                GoToSearchPoint(nextPoint);
            }
        }

        private void GoToSearchPoint(Vector3 point)
        {
            isMovingToSearchPoint = true;
            motor.MoveTo(point, Profile.SearchSpeed);
        }

        // ---------- Return ----------

        private void EnterReturn()
        {
            SetState(GuardState.Return);
            awareness.ResetAwareness();

            Vector3 destination = HasPatrolRoute
                ? patrolRoute.GetPoint(patrolRoute.GetClosestIndex(transform.position)).Point.position 
                : homePosition;

            motor.MoveTo(destination, Profile.PatrolSpeed);
        }

        private void UpdateReturn()
        {
            if (awareness.IsSuspicious)
            {
                EnterSuspicious();
                return;
            }

            if (motor.HasArrived)
            {
                EnterPatrol();
            }
        }

        // ---------- Glancing around ----------

        private void StartGlancing(Vector3 baseDirection)
        {
            baseDirection.y = 0f;
            glanceBaseDirection = baseDirection.sqrMagnitude > 0f ? baseDirection.normalized : transform.forward;

            // First glance after a full interval, so the guard settles into his facing first.
            nextGlanceTime = Time.time + Profile.LookAroundInterval;
        }

        private void UpdateGlancing()
        {
            if (!Profile.LookAroundEnabled || Time.time < nextGlanceTime)
            {
                return;
            }

            float angle = Random.Range(-Profile.LookAroundAngle, Profile.LookAroundAngle);
            motor.LookTowards(Quaternion.Euler(0f, angle, 0f) * glanceBaseDirection);

            float interval = Profile.LookAroundInterval;
            nextGlanceTime = Time.time + interval * Random.Range(1f - GlanceTimingVariation, 1f + GlanceTimingVariation);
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

#if UNITY_EDITOR
        // Writes the current state above every guard in the Scene view while playing.
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.6f, State.ToString());
        }
#endif
    }
}
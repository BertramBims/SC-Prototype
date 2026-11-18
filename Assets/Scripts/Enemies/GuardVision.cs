using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The guard's eyes. A few times per second it answers: can I see a target, and how well (0 to 1)?
    /// It doesn't decide anything. GuardAwareness turns "how well" into suspicion.
    /// Range and angle are public so a cone renderer (True Sight, minimap) can draw them.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    public sealed class GuardVision : MonoBehaviour
    {
        [Tooltip("Seconds between vision checks. 0.1 = ten times per second; plenty, and cheap.")]
        [SerializeField, Min(0.02f)] private float checkInterval = 0.1f;
        [Tooltip("What blocks sight (walls, cover). The target's and the guard's own layers are removed automatically.")]
        [SerializeField] private LayerMask occlusionLayers = ~0;

        public bool CanSeeTarget { get; private set; }
        public StealthTarget VisibleTarget { get; private set; }

        /// <summary>How clearly the target is seen right now, 0 (not at all) to 1 (clearly, up close).</summary>
        public float Visibility { get; private set; }

        public Vector3 LastSeenPosition { get; private set; }
        public bool HasSeenTarget => lastSeenTime > float.NegativeInfinity;

        public float ViewDistance => guard.Profile.ViewDistance;
        public float ViewAngle => guard.Profile.ViewAngle;
        public Vector3 EyePosition => transform.position + Vector3.up * guard.Profile.EyeHeight;

        private Guard guard;
        private float nextCheckTime;
        private float lastSeenTime = float.NegativeInfinity;

        // For "the guard saw you go in": the last time a target was seen while NOT hidden.
        private StealthTarget lastSeenUnhiddenTarget;
        private float lastSeenUnhiddenTime = float.NegativeInfinity;

        private void Awake()
        {
            guard = GetComponent<Guard>();
        }

        private void Update()
        {
            if (Time.time < nextCheckTime)
            {
                return;
            }

            nextCheckTime = Time.time + checkInterval;
            CheckTargets();
        }

        private void CheckTargets()
        {
            StealthTarget bestTarget = null;
            float bestVisibility = 0f;

            for (int i = 0; i < StealthTarget.All.Count; i++)
            {
                StealthTarget target = StealthTarget.All[i];
                float visibility = EvaluateTarget(target);
                if (visibility > bestVisibility)
                {
                    bestVisibility = visibility;
                    bestTarget = target;
                }
            }

            CanSeeTarget = bestTarget != null;
            VisibleTarget = bestTarget;
            Visibility = bestVisibility;

            if (!CanSeeTarget)
            {
                return;
            }

            LastSeenPosition = bestTarget.Position;
            lastSeenTime = Time.time;

            if (!bestTarget.IsHidden)
            {
                lastSeenUnhiddenTarget = bestTarget;
                lastSeenUnhiddenTime = Time.time;
            }
        }

        /// <summary>0 if the target can't be seen, otherwise how clearly (up to 1).</summary>
        private float EvaluateTarget(StealthTarget target)
        {
            GuardProfile profile = guard.Profile;
            Vector3 eye = EyePosition;
            Vector3 toTarget = target.ChestPoint - eye;
            float distance = toTarget.magnitude;

            if (distance > profile.ViewDistance)
            {
                return 0f;
            }

            // Flat angle: the cone is a wedge on the floor, so height differences don't matter.
            Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
            bool isInCone = Vector3.Angle(transform.forward, flatToTarget) <= profile.ViewAngle * 0.5f;
            bool isInPeripheral = distance <= profile.PeripheralRadius;

            if (!isInCone && !isInPeripheral)
            {
                return 0f;
            }

            if (!HasLineOfSight(eye, target))
            {
                return 0f;
            }

            // "Hidden isn't inviisible": hiding fails up close, or if the guard watched you go in.
            bool isClose = distance <= profile.CloseRange;
            if (target.IsHidden && !isClose && !SawTargetGoIntoHiding(target))
            {
                return 0f;
            }

            float visibility = Mathf.Lerp(1f, profile.FarVisibility, distance / profile.ViewDistance);

            if (!isInCone)
            {
                visibility *= profile.PeripheralVisiblity;
            }

            if (target.IsCrouching)
            {
                visibility *= profile.CrouchVisibility;
            }

            if (!target.IsMoving)
            {
                visibility *= profile.StilLVisibility;
            }

            return visibility;
        }

        private bool HasLineOfSight(Vector3 eye, StealthTarget target)
        {
            // Remove the target's own collider and the guard's own collider from the check.
            int mask = occlusionLayers & ~(1 << target.gameObject.layer) & ~(1 << gameObject.layer);

            // Seeing either the head or the chest is enough. Crouched behind low cover, both are blocked.
            bool canSeeHead = !Physics.Linecast(eye, target.HeadPoint, mask, QueryTriggerInteraction.Ignore);
            if (canSeeHead)
            {
                return true;
            }

            return !Physics.Linecast(eye, target.ChestPoint, mask, QueryTriggerInteraction.Ignore);
        }

        private bool SawTargetGoIntoHiding(StealthTarget target)
        {
            return target == lastSeenUnhiddenTarget
                && Time.time - lastSeenUnhiddenTime <= guard.Profile.HidingMemory;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Guard guardComponent = GetComponent<Guard>();
            if (guardComponent == null || guardComponent.Profile == null)
            {
                return;
            }

            GuardProfile profile = guardComponent.Profile;
            Vector3 origin = transform.position;
            Vector3 coneStart = Quaternion.Euler(0f, -profile.ViewAngle * 0.5f, 0f) * transform.forward;

            UnityEditor.Handles.color = new Color(1f, 1f, 0f, 0.08f);
            UnityEditor.Handles.DrawSolidArc(origin, Vector3.up, coneStart, profile.ViewAngle, profile.ViewDistance);

            UnityEditor.Handles.color = new Color(1f, 0.5f, 0f, 0.6f);
            UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, profile.PeripheralRadius);

            UnityEditor.Handles.color = new Color(1f, 0f, 0f, 0.6f);
            UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, profile.CloseRange);

            if (Application.isPlaying && CanSeeTarget && VisibleTarget != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(EyePosition, VisibleTarget.ChestPoint);
            }
        }
#endif
    }
}
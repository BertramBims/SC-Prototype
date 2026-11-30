using System;
using System.Collections.Generic;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Lets a guard notice downed comrades. A body in the vision cone, in plain sight for a moment,
    /// is reported to the brain once. Each guard remembers the bodies he has already found.
    /// </summary>
    [RequireComponent(typeof(Guard))]
    [RequireComponent(typeof(GuardBrain))]
    [RequireComponent(typeof(GuardVision))]
    public sealed class GuardBodySpotter : MonoBehaviour
    {
        [Tooltip("Seconds between checks.")]
        [SerializeField, Min(0.02f)] private float checkInterval = 0.2f;
        [Tooltip("A body is harder to make out than a person: this fraction of normal view distance.")]
        [SerializeField, Range(0f, 1f)] private float sightRangeFraction = 0.75f;
        [Tooltip("Seconds a body must stay in view before it registers.")]
        [SerializeField, Min(0f)] private float noticeTime = 0.4f;
        [Tooltip("What blocks sight. The guard's own layer is removed automatically.")]
        [SerializeField] private LayerMask occlusionLayers = ~0;

        /// <summary>This guard found a body and raised the alarm.</summary>
        public event Action AlarmRaised;

        private readonly List<GuardKnockout> foundBodies = new List<GuardKnockout>();
        private Guard guard;
        private GuardBrain brain;
        private GuardVision vision;
        private GuardKnockout candidate;
        private float candidateSince;
        private float nextCheckTime;

        private void Awake()
        {
            guard = GetComponent<Guard>();
            brain = GetComponent<GuardBrain>();
            vision = GetComponent<GuardVision>();
        }

        private void Update()
        {
            if (Time.time < nextCheckTime)
            {
                return;
            }

            nextCheckTime = Time.time + checkInterval;

            // A chasing guard isn't looking around. He can find the body afterwards.
            GuardKnockout body = brain.State == GuardState.Alert ? null : FindVisibleBody();
            if (body != candidate)
            {
                candidate = body;
                candidateSince = Time.time;
            }

            if (candidate == null || Time.time - candidateSince < noticeTime)
            {
                return;
            }

            foundBodies.Add(candidate);
            if (brain.ReportBody(candidate.transform.position))
            {
                AlarmRaised?.Invoke();
            }

            candidate = null;
        }

        private GuardKnockout FindVisibleBody()
        {
            for (int i = 0; i < GuardKnockout.Fallen.Count; i++)
            {
                GuardKnockout body = GuardKnockout.Fallen[i];
                if (!foundBodies.Contains(body) && CanSee(body.BodyPoint))
                {
                    return body;
                }
            }

            return null;
        }

        private bool CanSee(Vector3 point)
        {
            GuardProfile profile = guard.Profile;
            Vector3 eye = vision.EyePosition;
            Vector3 toPoint = point - eye;
            Vector3 flat = new Vector3(toPoint.x, 0f, toPoint.z);
            float distance = flat.magnitude;

            if (distance > profile.ViewDistance * sightRangeFraction)
            {
                return false;
            }

            bool isInCone = Vector3.Angle(transform.forward, flat) <= profile.ViewAngle * 0.5f;
            if (!isInCone && distance > profile.PeripheralRadius)
            {
                return false;
            }

            int mask = occlusionLayers & ~(1 << gameObject.layer);
            return !Physics.Linecast(eye, point, mask, QueryTriggerInteraction.Ignore);
        }
    }
}

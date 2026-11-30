using System;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Combat
{
    /// <summary>
    /// A flat-flying projectile. It checks the path it covers each frame with a sphere cast
    /// (no Rigidbody), so it can't tunnel through thin things at high speed.
    /// Hitting something IHittable downs it; anything else is a miss that makes a distraction noise.
    /// </summary>
    public sealed class Bolt : MonoBehaviour
    {
        // How far a miss is pulled out of the surface, so the surface itself doesn't muffle its own noise.
        private const float ImpactBackOff = 0.3f;
        private const float GroundSearchDistance = 10f;
        private const int MaxPointBlankHits = 4;

        [Header("Flight")]
        [SerializeField, Min(1f)] private float speed = 30f;
        [SerializeField, Min(1f)] private float maxRange = 15f;
        [Tooltip("Thickness of the hit check. Bigger = more forgiving aim.")]
        [SerializeField, Min(0.01f)] private float hitRadius = 0.2f;
        [Tooltip("What the bolt can hit. The shooter's layer is removed automatically.")]
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Miss")]
        [Tooltip("How far the clatter of a miss can be heard.")]
        [SerializeField, Min(0f)] private float missNoiseRadius = 8f;

        /// <summary>Raised when the bolt is done, so its pool can take it back.</summary>
        public event Action<Bolt> Finished;

        public float MaxRange => maxRange;
        public LayerMask HitLayers => hitLayers;
        /// <summary>Where the bolt came down. Valid once Finished is raised.</summary>
        public Vector3 LandingPoint { get; private set; }

        private readonly Collider[] pointBlankHits = new Collider[MaxPointBlankHits];
        private GameObject source;
        private Vector3 direction;
        private float distanceTravelled;
        private int activeMask;
        private bool isFlying;

        public void Launch(Vector3 origin, Vector3 launchDirection, GameObject shooter)
        {
            source = shooter;
            direction = launchDirection.normalized;
            distanceTravelled = 0f;
            activeMask = hitLayers & ~(1 << shooter.layer);
            isFlying = true;

            transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction, Vector3.up));
            CheckPointBlank(origin);
        }

        private void Update()
        {
            if (!isFlying)
            {
                return;
            }

            float step = Mathf.Min(speed * Time.deltaTime, maxRange - distanceTravelled);
            if (Physics.SphereCast(transform.position, hitRadius, direction, out RaycastHit hit, step, activeMask, QueryTriggerInteraction.Ignore))
            {
                HandleHit(hit.collider, hit.point + hit.normal * ImpactBackOff);
                return;
            }

            transform.position += direction * step;
            distanceTravelled += step;

            if (distanceTravelled >= maxRange)
            {
                Miss(transform.position);
            }
        }

        // A sphere cast ignores colliders it starts inside, so a target right next to the shooter needs its own check.
        private void CheckPointBlank(Vector3 origin)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, hitRadius, pointBlankHits, activeMask, QueryTriggerInteraction.Ignore);
            if (count > 0)
            {
                HandleHit(pointBlankHits[0], origin);
            }
        }

        private void HandleHit(Collider other, Vector3 impactPoint)
        {
            IHittable hittable = other.GetComponentInParent<IHittable>();
            if (hittable == null)
            {
                Miss(impactPoint);
                return;
            }

            // Hit first: a downed target drops its collider, so the floor search goes past it.
            hittable.TakeHit(direction);
            LandingPoint = FindFloor(impactPoint);
            Finish();
        }

        private void Miss(Vector3 point)
        {
            // Guards walk to the noise, so put it on the floor under the impact.
            LandingPoint = FindFloor(point);
            NoiseEvents.Emit(new NoiseEvent(LandingPoint, missNoiseRadius, NoiseKind.Distraction, source));
            Finish();
        }

        private Vector3 FindFloor(Vector3 point)
        {
            bool isHit = Physics.Raycast(point, Vector3.down, out RaycastHit ground, GroundSearchDistance, activeMask, QueryTriggerInteraction.Ignore);
            return isHit ? ground.point : point;
        }

        private void Finish()
        {
            isFlying = false;
            Finished?.Invoke(this);
        }
    }
}

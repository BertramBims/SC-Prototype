using System;
using StillCursed.Combat;
using StillCursed.Stealth;
using UnityEngine;
using UnityEngine.Pool;

namespace StillCursed.Player
{
    /// <summary>
    /// Aiming and shooting. Right stick: push to aim in that direction. Mouse: hold aim, point with the cursor.
    /// The attack button fires while aiming. One bolt, then a short reload. PlayerAmmo, if present,
    /// limits how many bolts there are.
    /// </summary>
    /// Runs after PlayerDash (-10) and before PlayerMovement (0), so facing is set before movement turns the body.
    [DefaultExecutionOrder(-5)]
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerActionController))]
    [RequireComponent(typeof(StealthTarget))]
    public sealed class PlayerRanged : MonoBehaviour
    {
        private const float MinDirectionSqrMagnitude = 0.0001f;
        private const float PointerRayLength = 200f;
        private const int PoolCapacity = 4;
        private const int MaxAssistCandidates = 16;

        [Header("References")]
        [SerializeField] private Bolt boltPrefab;
        [Tooltip("Turns the mouse position into a world direction.")]
        [SerializeField] private Camera aimCamera;
        [Tooltip("Its Y rotation defines 'up' on the right stick. Use the camera rig.")]
        [SerializeField] private Transform aimReference;

        [Header("Shooting")]
        [SerializeField, Min(0f)] private float reloadTime = 1.2f;
        [Tooltip("Seconds you're locked into the shot (no dash or crouch).")]
        [SerializeField, Min(0f)] private float shotRecovery = 0.15f;
        [Tooltip("A press this many seconds before the shot is ready still counts.")]
        [SerializeField, Min(0f)] private float inputBufferTime = 0.12f;

        [Header("Aiming")]
        [Tooltip("How far the right stick must be pushed before you're aiming.")]
        [SerializeField, Range(0.05f, 0.95f)] private float stickAimThreshold = 0.3f;
        [Tooltip("Pointing the mouse at something on these layers aims straight at it.")]
        [SerializeField] private LayerMask targetLayers;

        [Header("Gamepad aim assist")]
        [Tooltip("A target within this many degrees of the stick direction pulls the aim toward it. 0 = off.")]
        [SerializeField, Range(0f, 45f)] private float assistAngle = 12f;
        [Tooltip("How much of the gap is closed. 0 = none, 1 = snaps onto the target.")]
        [SerializeField, Range(0f, 1f)] private float assistStrength = 0.7f;

        /// <summary>Raised when a bolt leaves. For sound, screen shake and the shoot animation.</summary>
        public event Action Fired;
        /// <summary>One of this player's bolts struck something or ran out of range.</summary>
        public event Action<Bolt> BoltImpacted;

        public bool IsAiming { get; private set; }
        public Vector3 AimDirection { get; private set; }
        public Vector3 AimOrigin => stealthTarget.ChestPoint;
        public bool IsLoaded => Time.time >= reloadEndTime && !IsOutOfBolts;
        public float Range => boltPrefab != null ? boltPrefab.MaxRange : 0f;
        public int HitMask => boltPrefab != null ? boltPrefab.HitLayers & ~(1 << gameObject.layer) : 0;

        private bool IsOutOfBolts => ammo != null && ammo.IsEmpty;

        private PlayerAmmo ammo;
        private PlayerInputReader input;
        private PlayerMovement movement;
        private PlayerActionController actions;
        private StealthTarget stealthTarget;
        private ObjectPool<Bolt> boltPool;
        private readonly Collider[] assistCandidates = new Collider[MaxAssistCandidates];

        private bool isRecovering;
        private float recoveryEndTime;
        private float reloadEndTime;
        private float bufferedPressTime = float.NegativeInfinity;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            movement = GetComponent<PlayerMovement>();
            actions = GetComponent<PlayerActionController>();
            stealthTarget = GetComponent<StealthTarget>();
            // Optional: leave PlayerAmmo off for unlimited bolts.
            TryGetComponent(out ammo);

            if (boltPrefab == null || aimCamera == null)
            {
                Debug.LogError($"[{nameof(PlayerRanged)}] Bolt Prefab or Aim Camera is not assigned.", this);
                enabled = false;
                return;
            }

            boltPool = new ObjectPool<Bolt>(CreateBolt, ShowBolt, HideBolt, DestroyBolt, defaultCapacity: PoolCapacity);
        }

        private void OnEnable()
        {
            input.AttackPressed += HandleAttackPressed;
        }

        private void OnDisable()
        {
            input.AttackPressed -= HandleAttackPressed;

            IsAiming = false;
            movement.ClearFacingOverride();
            EndRecovery();
        }

        private void Update()
        {
            UpdateAim();

            if (isRecovering && Time.time >= recoveryEndTime)
            {
                EndRecovery();
            }

            bool hasBufferedPress = Time.time - bufferedPressTime <= inputBufferTime;
            if (hasBufferedPress && IsAiming && IsOutOfBolts)
            {
                bufferedPressTime = float.NegativeInfinity;
                ammo.ReportEmpty();
                return;
            }

            if (hasBufferedPress && TryFire())
            {
                bufferedPressTime = float.NegativeInfinity;
            }
        }

        private void HandleAttackPressed()
        {
            bufferedPressTime = Time.time;
        }

        private void UpdateAim()
        {
            // The stick wins: if it's pushed, the player is clearly on the gamepad.
            if (TryGetStickDirection(out Vector3 direction) || TryGetPointerDirection(out direction))
            {
                IsAiming = true;
                AimDirection = direction;
                movement.SetFacingOverride(direction);
                return;
            }

            IsAiming = false;
            movement.ClearFacingOverride();
        }

        private bool TryGetStickDirection(out Vector3 direction)
        {
            direction = Vector3.zero;
            Vector2 stick = input.AimDirectionInput;
            if (stick.sqrMagnitude < stickAimThreshold * stickAimThreshold)
            {
                return false;
            }

            float yaw = aimReference != null ? aimReference.eulerAngles.y : 0f;
            direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(stick.x, 0f, stick.y).normalized;
            direction = ApplyAimAssist(direction);
            return true;
        }

        // Cheat for feel: a thumbstick is far less precise than a mouse, so bend the aim toward
        // the visible target closest to where the stick already points.
        private Vector3 ApplyAimAssist(Vector3 direction)
        {
            Vector3 origin = AimOrigin;
            int count = Physics.OverlapSphereNonAlloc(origin, Range, assistCandidates, targetLayers, QueryTriggerInteraction.Ignore);

            float bestAngle = assistAngle;
            Vector3 bestDirection = direction;

            for (int i = 0; i < count; i++)
            {
                Vector3 center = assistCandidates[i].bounds.center;
                Vector3 toTarget = new Vector3(center.x - origin.x, 0f, center.z - origin.z);
                float angle = Vector3.Angle(direction, toTarget);

                if (angle < bestAngle && HasClearShot(origin, toTarget))
                {
                    bestAngle = angle;
                    bestDirection = toTarget.normalized;
                }
            }

            return Vector3.Slerp(direction, bestDirection, assistStrength).normalized;
        }

        // No pulling toward targets behind walls: check the flat path the bolt would actually fly.
        private bool HasClearShot(Vector3 origin, Vector3 toTarget)
        {
            int blockers = HitMask & ~targetLayers;
            return !Physics.Raycast(origin, toTarget.normalized, toTarget.magnitude, blockers, QueryTriggerInteraction.Ignore);
        }

        private bool TryGetPointerDirection(out Vector3 direction)
        {
            direction = Vector3.zero;
            if (!input.IsAimHeld)
            {
                return false;
            }

            Ray ray = aimCamera.ScreenPointToRay(input.PointerScreenPosition);
            if (!TryGetAimPoint(ray, out Vector3 aimPoint))
            {
                return false;
            }

            Vector3 flat = aimPoint - AimOrigin;
            flat.y = 0f;
            direction = flat.sqrMagnitude > MinDirectionSqrMagnitude ? flat.normalized : transform.forward;
            return true;
        }

        private bool TryGetAimPoint(Ray ray, out Vector3 aimPoint)
        {
            // Cheat for feel: with a tilted camera, "the cursor is on the guard" should simply hit the guard.
            if (Physics.Raycast(ray, out RaycastHit hit, PointerRayLength, targetLayers, QueryTriggerInteraction.Ignore))
            {
                aimPoint = hit.collider.bounds.center;
                return true;
            }

            // Otherwise use the flat plane the bolt flies in.
            Plane flightPlane = new Plane(Vector3.up, AimOrigin);
            bool isHit = flightPlane.Raycast(ray, out float distance);
            aimPoint = isHit ? ray.GetPoint(distance) : Vector3.zero;
            return isHit;
        }

        private bool TryFire()
        {
            if (!IsAiming || !IsLoaded || !actions.TryBegin(PlayerAction.Shooting))
            {
                return false;
            }

            isRecovering = true;
            recoveryEndTime = Time.time + shotRecovery;
            reloadEndTime = Time.time + reloadTime;

            if (ammo != null)
            {
                ammo.Use();
            }

            boltPool.Get().Launch(AimOrigin, AimDirection, gameObject);
            Fired?.Invoke();
            return true;
        }

        private void EndRecovery()
        {
            if (!isRecovering)
            {
                return;
            }

            isRecovering = false;
            actions.End(PlayerAction.Shooting);
        }

        private Bolt CreateBolt()
        {
            Bolt bolt = Instantiate(boltPrefab);
            bolt.Impacted += HandleBoltImpacted;
            bolt.Finished += HandleBoltFinished;
            return bolt;
        }

        private void HandleBoltImpacted(Bolt bolt)
        {
            BoltImpacted?.Invoke(bolt);
        }

        private void HandleBoltFinished(Bolt bolt)
        {
            if (ammo != null)
            {
                ammo.LeaveOnGround(bolt.LandingPoint, bolt.transform.forward);
            }

            boltPool.Release(bolt);
        }

        private static void ShowBolt(Bolt bolt)
        {
            bolt.gameObject.SetActive(true);
        }

        private static void HideBolt(Bolt bolt)
        {
            bolt.gameObject.SetActive(false);
        }

        private static void DestroyBolt(Bolt bolt)
        {
            Destroy(bolt.gameObject);
        }
    }
}

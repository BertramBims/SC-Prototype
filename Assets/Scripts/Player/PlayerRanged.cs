using System;
using StillCursed.Combat;
using StillCursed.Stealth;
using UnityEngine;
using UnityEngine.Pool;

namespace StillCursed.Player
{
    /// <summary>
    /// Aiming and shooting. Right stick: push to aim in that direction. Mouse: hold aim, point with the cursor.
    /// The attack button fires while aiming. One bolt, then a short reload; ammo is unlimited.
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

        /// <summary>Raised when a bolt leaves. For sound, screen shake and the shoot animation.</summary>
        public event Action Fired;

        public bool IsAiming { get; private set; }
        public Vector3 AimDirection { get; private set; }
        public Vector3 AimOrigin => stealthTarget.ChestPoint;
        public bool IsLoaded => Time.time >= reloadEndTime;
        public float Range => boltPrefab != null ? boltPrefab.MaxRange : 0f;
        public int HitMask => boltPrefab != null ? boltPrefab.HitLayers & ~(1 << gameObject.layer) : 0;

        private PlayerInputReader input;
        private PlayerMovement movement;
        private PlayerActionController actions;
        private StealthTarget stealthTarget;
        private ObjectPool<Bolt> boltPool;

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
            return true;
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
            bolt.Finished += boltPool.Release;
            return bolt;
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

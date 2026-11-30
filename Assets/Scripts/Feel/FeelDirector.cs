using StillCursed.Combat;
using StillCursed.Enemies;
using StillCursed.Player;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Feel
{
    /// <summary>
    /// Decides what each gameplay moment feels like. It only listens to events and calls the
    /// shake, hit-stop, particle, blood and rumble pieces; no gameplay depends on it.
    /// All the tuning for "how hard does this hit" is here.
    /// </summary>
    public sealed class FeelDirector : MonoBehaviour
    {
        // Ground dust starts at this height, so the grass doesn't swallow it.
        private const float DustHeight = 0.45f;

        [Header("Player")]
        [SerializeField] private PlayerRanged ranged;
        [SerializeField] private PlayerDash dash;
        [SerializeField] private PlayerCrouch crouch;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerConcealment concealment;
        [SerializeField] private PlayerNoiseEmitter noiseEmitter;
        [SerializeField] private PlayerAmmo ammo;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private StealthTarget stealthTarget;
        [SerializeField] private CombatState combat;

        [Header("Effects")]
        [SerializeField] private CameraShake shake;
        [SerializeField] private HitStop hitStop;
        [SerializeField] private BloodStains blood;
        [SerializeField] private ParticleBurst muzzle;
        [SerializeField] private ParticleBurst sparks;
        [SerializeField] private ParticleBurst dust;
        [SerializeField] private ParticleBurst bloodBurst;
        [SerializeField] private ParticleBurst leaves;
        [SerializeField] private ParticleBurst sparkle;

        [Header("Shake (0 to 1)")]
        [SerializeField, Range(0f, 1f)] private float shotShake = 0.22f;
        [SerializeField, Range(0f, 1f)] private float wallShake = 0.18f;
        [SerializeField, Range(0f, 1f)] private float hitShake = 0.65f;
        [SerializeField, Range(0f, 1f)] private float bodyFallShake = 0.3f;
        [SerializeField, Range(0f, 1f)] private float spottedShake = 0.45f;
        [SerializeField, Range(0f, 1f)] private float caughtShake = 0.8f;

        [Header("Stutter (seconds)")]
        [SerializeField, Range(0f, 0.3f)] private float hitStopTime = 0.11f;

        [Header("Bushes")]
        [Tooltip("Seconds between leaf puffs while moving through a bush.")]
        [SerializeField, Min(0.05f)] private float rustleInterval = 0.3f;

        private bool wasInCombat;
        private bool wasInBush;
        private float nextRustleTime;
        private int lastAmmoCount;

        private void OnEnable()
        {
            ranged.Fired += HandleFired;
            ranged.BoltImpacted += HandleBoltImpacted;
            dash.DashStarted += HandleDash;
            dash.DashEnded += HandleDash;
            noiseEmitter.NoiseEmitted += HandleFootstep;
            ammo.Changed += HandleAmmoChanged;
            stealthTarget.Caught += HandleCaught;
            GuardKnockout.AnyKnockedOut += HandleGuardHit;
            NoiseEvents.NoiseMade += HandleNoise;
        }

        private void OnDisable()
        {
            ranged.Fired -= HandleFired;
            ranged.BoltImpacted -= HandleBoltImpacted;
            dash.DashStarted -= HandleDash;
            dash.DashEnded -= HandleDash;
            noiseEmitter.NoiseEmitted -= HandleFootstep;
            ammo.Changed -= HandleAmmoChanged;
            stealthTarget.Caught -= HandleCaught;
            GuardKnockout.AnyKnockedOut -= HandleGuardHit;
            NoiseEvents.NoiseMade -= HandleNoise;
        }

        private void Start()
        {
            lastAmmoCount = ammo.Count;
        }

        private void Update()
        {
            UpdateSpotted();
            UpdateBushRustle();
        }

        private void UpdateSpotted()
        {
            if (combat.IsInCombat && !wasInCombat)
            {
                shake.Add(spottedShake);
                input.Rumble(0.5f, 0.3f, 0.25f);
            }

            wasInCombat = combat.IsInCombat;
        }

        private void UpdateBushRustle()
        {
            bool isInBush = concealment.IsInHidingZone;
            Vector3 centre = movement.transform.position + Vector3.up * 0.7f;

            if (isInBush && !wasInBush)
            {
                leaves.Play(centre, Vector3.up);
            }
            else if (isInBush && movement.IsMoving && Time.time >= nextRustleTime)
            {
                nextRustleTime = Time.time + rustleInterval;
                leaves.Play(centre, Vector3.up, 0.4f);
            }

            wasInBush = isInBush;
        }

        private void HandleFired()
        {
            muzzle.Play(ranged.AimOrigin + ranged.AimDirection * 0.7f, ranged.AimDirection);
            shake.Add(shotShake);
            input.Rumble(0.15f, 0.5f, 0.08f);
        }

        private void HandleBoltImpacted(Bolt bolt)
        {
            // Hitting a guard has its own, bigger reaction.
            if (!bolt.HasStruckSurface || bolt.HasHitTarget)
            {
                return;
            }

            sparks.Play(bolt.ImpactPoint, -bolt.Direction);
            dust.Play(bolt.ImpactPoint, -bolt.Direction, 0.6f);
            shake.Add(wallShake);
        }

        private void HandleGuardHit(GuardKnockout guard)
        {
            Vector3 direction = guard.LastHitDirection;
            Vector3 chest = guard.transform.position + Vector3.up * 1.2f;

            bloodBurst.Play(chest, direction);
            bloodBurst.Play(chest, -direction, 0.3f);
            blood.Spray(guard.transform.position, direction);
            shake.Add(hitShake);
            hitStop.Freeze(hitStopTime);
            input.Rumble(0.8f, 0.6f, 0.18f);
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.BodyFall || noise.Source == null
                || !noise.Source.TryGetComponent(out GuardKnockout guard))
            {
                return;
            }

            Vector3 body = guard.BodyPoint;
            dust.Play(new Vector3(body.x, noise.Position.y + DustHeight, body.z), Vector3.up, 1.6f);
            blood.Pool(new Vector3(body.x, noise.Position.y, body.z));

            // Only shake for a body the player is close enough to feel.
            float distance = Vector3.Distance(movement.transform.position, body);
            shake.Add(bodyFallShake * Mathf.Clamp01(1f - distance / noise.Radius));
        }

        private void HandleDash()
        {
            dust.Play(movement.transform.position + Vector3.up * DustHeight, -movement.transform.forward, 1.4f);
        }

        private void HandleFootstep(NoiseEvent noise)
        {
            if (noise.Kind == NoiseKind.Footstep && !crouch.IsCrouching)
            {
                dust.Play(noise.Position + Vector3.up * DustHeight, Vector3.up, 0.3f);
            }
        }

        private void HandleAmmoChanged()
        {
            if (ammo.Count > lastAmmoCount)
            {
                sparkle.Play(movement.transform.position + Vector3.up, Vector3.up);
                input.Rumble(0f, 0.3f, 0.05f);
            }

            lastAmmoCount = ammo.Count;
        }

        private void HandleCaught()
        {
            shake.Add(caughtShake);
            input.Rumble(1f, 0.8f, 0.4f);
        }
    }
}

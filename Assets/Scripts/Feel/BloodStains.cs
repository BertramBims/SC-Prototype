using UnityEngine;

namespace StillCursed.Feel
{
    /// <summary>
    /// Blood on the world. Stains are not objects: they're a list of circles handed to the shaders,
    /// which colour whatever lies inside them (ground, floors, wall bases and grass blades alike).
    /// The list is a ring: when it's full, the oldest stain is reused.
    /// </summary>
    public sealed class BloodStains : MonoBehaviour
    {
        // Must match MAX_BLOOD_STAINS in BloodStains.hlsl.
        private const int MaxStains = 96;
        private const int MaxPools = 16;
        private const float GroundSearchHeight = 1.5f;

        private static readonly int StainsId = Shader.PropertyToID("_BloodStains");
        private static readonly int CountId = Shader.PropertyToID("_BloodCount");
        private static readonly int ColorId = Shader.PropertyToID("_BloodColor");

        [Tooltip("Alpha is how strongly it covers the surface.")]
        [SerializeField] private Color color = new Color(0.32f, 0.01f, 0.02f, 0.9f);

        [Header("Spray from a hit")]
        [SerializeField, Min(0)] private int dropCount = 7;
        [Tooltip("How far past the target drops can land.")]
        [SerializeField, Min(0f)] private float sprayDistance = 2.2f;
        [SerializeField] private Vector2 dropRadius = new Vector2(0.12f, 0.34f);

        [Header("Pool under a body")]
        [SerializeField, Min(0f)] private float poolRadius = 0.85f;
        [SerializeField, Min(0.1f)] private float poolGrowTime = 4f;
        [Tooltip("What blood can't pass through, and can land on.")]
        [SerializeField] private LayerMask surfaceLayers = ~0;

        private readonly Vector4[] stains = new Vector4[MaxStains];
        private readonly int[] poolStains = new int[MaxPools];
        private readonly float[] poolStartTimes = new float[MaxPools];
        private int stainCount;
        private int nextStain;
        private int nextPool;
        private bool hasChanged;

        private void Awake()
        {
            for (int i = 0; i < MaxPools; i++)
            {
                poolStains[i] = -1;
            }
        }

        private void OnEnable()
        {
            Shader.SetGlobalColor(ColorId, color);
            hasChanged = true;
        }

        private void OnDisable()
        {
            // Shader globals outlive Play mode, so clear them or the editor keeps the blood.
            Shader.SetGlobalFloat(CountId, 0f);
        }

        /// <summary>Drops on the ground beyond whatever was hit, along the direction of the hit.</summary>
        public void Spray(Vector3 origin, Vector3 direction)
        {
            Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 chest = origin + Vector3.up;

            for (int i = 0; i < dropCount; i++)
            {
                float forward = Random.Range(0.2f, sprayDistance);
                // The further a drop flies, the wider it can drift and the smaller it lands.
                float drift = Random.Range(-0.35f, 0.35f) * forward;
                Vector3 target = chest + flat * forward + side * drift;

                if (Physics.Linecast(chest, target, out RaycastHit wall, surfaceLayers, QueryTriggerInteraction.Ignore))
                {
                    target = wall.point - flat * 0.1f;
                }

                float radius = Mathf.Lerp(dropRadius.y, dropRadius.x, forward / sprayDistance);
                Add(FindGround(target, origin.y), radius);
            }

            Add(FindGround(chest, origin.y), dropRadius.y);
        }

        /// <summary>A stain that spreads slowly, for a body lying still.</summary>
        public void Pool(Vector3 position)
        {
            poolStains[nextPool] = Add(FindGround(position + Vector3.up, position.y), 0.05f);
            poolStartTimes[nextPool] = Time.time;
            nextPool = (nextPool + 1) % MaxPools;
        }

        private void LateUpdate()
        {
            GrowPools();

            if (!hasChanged)
            {
                return;
            }

            hasChanged = false;
            Shader.SetGlobalVectorArray(StainsId, stains);
            Shader.SetGlobalFloat(CountId, stainCount);
        }

        private int Add(Vector3 position, float radius)
        {
            int index = nextStain;
            // A pool being overwritten must stop growing, or it would resize the new stain.
            for (int i = 0; i < MaxPools; i++)
            {
                if (poolStains[i] == index)
                {
                    poolStains[i] = -1;
                }
            }

            stains[index] = new Vector4(position.x, position.y, position.z, radius);
            nextStain = (nextStain + 1) % MaxStains;
            stainCount = Mathf.Min(stainCount + 1, MaxStains);
            hasChanged = true;
            return index;
        }

        private void GrowPools()
        {
            for (int i = 0; i < MaxPools; i++)
            {
                int index = poolStains[i];
                if (index < 0)
                {
                    continue;
                }

                float progress = Mathf.Clamp01((Time.time - poolStartTimes[i]) / poolGrowTime);
                stains[index].w = Mathf.Lerp(0.05f, poolRadius, Mathf.Sqrt(progress));
                hasChanged = true;

                if (progress >= 1f)
                {
                    poolStains[i] = -1;
                }
            }
        }

        private Vector3 FindGround(Vector3 point, float fallbackHeight)
        {
            Vector3 from = new Vector3(point.x, fallbackHeight + GroundSearchHeight, point.z);
            bool isHit = Physics.Raycast(from, Vector3.down, out RaycastHit hit, GroundSearchHeight * 2f, surfaceLayers, QueryTriggerInteraction.Ignore);
            return isHit ? hit.point : new Vector3(point.x, fallbackHeight, point.z);
        }
    }
}

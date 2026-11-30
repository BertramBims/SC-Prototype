using System.Collections.Generic;
using UnityEngine;

namespace StillCursed.World
{
    /// <summary>
    /// A warm pool of light for lanterns and fires. The toon shaders only use the sun and moon, so
    /// these are handed to them separately. Looks only: guards don't see any better in it.
    /// </summary>
    public sealed class GlowLight : MonoBehaviour
    {
        // Must match MAX_GLOWS in GlowLights.hlsl.
        private const int MaxGlows = 24;

        private static readonly List<GlowLight> all = new List<GlowLight>();
        private static readonly Vector4[] positions = new Vector4[MaxGlows];
        private static readonly Vector4[] colors = new Vector4[MaxGlows];
        private static readonly int PositionsId = Shader.PropertyToID("_GlowPositions");
        private static readonly int ColorsId = Shader.PropertyToID("_GlowColors");
        private static readonly int CountId = Shader.PropertyToID("_GlowCount");
        private static int uploadedFrame = -1;

        [SerializeField] private Color color = new Color(1f, 0.58f, 0.22f);
        [SerializeField, Min(0f)] private float intensity = 3f;
        [Tooltip("How far the light reaches, in metres.")]
        [SerializeField, Min(0.1f)] private float radius = 5f;

        [Header("Flicker")]
        [SerializeField, Range(0f, 1f)] private float flicker = 0.18f;
        [SerializeField, Min(0f)] private float flickerSpeed = 7f;

        private float seed;

        private void OnEnable()
        {
            // Different seeds keep neighbouring flames from flickering together.
            seed = Random.value * 100f;
            all.Add(this);
        }

        private void OnDisable()
        {
            all.Remove(this);
            if (all.Count == 0)
            {
                Shader.SetGlobalFloat(CountId, 0f);
            }
        }

        private void LateUpdate()
        {
            // The first light to update each frame sends the whole list.
            if (uploadedFrame == Time.frameCount)
            {
                return;
            }

            uploadedFrame = Time.frameCount;
            Upload();
        }

        private static void Upload()
        {
            int count = Mathf.Min(all.Count, MaxGlows);
            for (int i = 0; i < count; i++)
            {
                GlowLight glow = all[i];
                Vector3 position = glow.transform.position;
                float noise = Mathf.PerlinNoise(glow.seed, Time.time * glow.flickerSpeed) - 0.5f;
                float strength = glow.intensity * (1f + noise * 2f * glow.flicker);
                Color linear = glow.color.linear * strength;

                positions[i] = new Vector4(position.x, position.y, position.z, glow.radius);
                colors[i] = new Vector4(linear.r, linear.g, linear.b, 0f);
            }

            Shader.SetGlobalVectorArray(PositionsId, positions);
            Shader.SetGlobalVectorArray(ColorsId, colors);
            Shader.SetGlobalFloat(CountId, count);
        }

        // Static lists survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            uploadedFrame = -1;
            Shader.SetGlobalFloat(CountId, 0f);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
#endif
    }
}

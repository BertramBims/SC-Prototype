using UnityEngine;

namespace StillCursed.Feel
{
    /// <summary>
    /// One kind of particle puff (sparks, dust, blood, leaves), tuned in the Inspector and fired from
    /// code. The particles are plain coloured squares, which suits the pixel look.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ParticleBurst : MonoBehaviour
    {
        private const int MaxParticles = 512;

        [SerializeField] private Material material;

        [Header("Look")]
        [Tooltip("Each particle gets a colour between these two.")]
        [SerializeField] private Color colorA = Color.white;
        [SerializeField] private Color colorB = Color.grey;
        [SerializeField] private Vector2 size = new Vector2(0.06f, 0.12f);

        [Header("Motion")]
        [SerializeField, Min(0)] private int count = 10;
        [SerializeField] private Vector2 speed = new Vector2(1f, 3f);
        [SerializeField] private Vector2 lifetime = new Vector2(0.2f, 0.5f);
        [Tooltip("0 = straight along the direction, 1 = every direction.")]
        [SerializeField, Range(0f, 1f)] private float spread = 0.4f;
        [Tooltip("Extra upward speed.")]
        [SerializeField] private float lift;
        [Tooltip("1 = falls like a normal object, 0 = floats.")]
        [SerializeField] private float gravity = 1f;
        [Tooltip("Particles start within this distance of the point.")]
        [SerializeField, Min(0f)] private float startRadius = 0.1f;

        private ParticleSystem system;

        private void Awake()
        {
            system = GetComponent<ParticleSystem>();
            Configure();
        }

        /// <param name="amount">Scales the number of particles, for smaller or bigger puffs.</param>
        public void Play(Vector3 position, Vector3 direction, float amount = 1f)
        {
            int total = Mathf.RoundToInt(count * amount);
            for (int i = 0; i < total; i++)
            {
                Vector3 heading = Vector3.Slerp(direction.normalized, Random.onUnitSphere, spread);

                ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams
                {
                    position = position + Random.insideUnitSphere * startRadius,
                    velocity = heading * Random.Range(speed.x, speed.y) + Vector3.up * lift,
                    startSize = Random.Range(size.x, size.y),
                    startLifetime = Random.Range(lifetime.x, lifetime.y),
                    startColor = Color.Lerp(colorA, colorB, Random.value)
                };
                system.Emit(particle, 1);
            }
        }

        // Set up in code, so the Inspector only shows the settings that matter.
        private void Configure()
        {
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxParticles;
            main.gravityModifier = gravity;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colour = system.colorOverLifetime;
            colour.enabled = true;
            colour.color = fade;

            ParticleSystemRenderer particleRenderer = system.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;

            system.Play();
        }
    }
}

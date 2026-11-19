using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// One round: where it happened, how far it carries, what kind it is, and who made it.
    /// A small read-only struct: cheap to pass around and nobody can change it on the way.
    /// </summary>
    public readonly struct NoiseEvent
    {
        public NoiseEvent(Vector3 position, float radius, NoiseKind kind, GameObject source)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
            Source = source;
        }

        public Vector3 Position { get; }
        public float Radius { get; }
        public NoiseKind Kind { get; }
        public GameObject Source { get; }
    }
}
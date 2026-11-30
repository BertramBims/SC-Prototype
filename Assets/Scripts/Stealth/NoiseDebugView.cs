using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// DEBUG: draws a circle for every noise, for a moment, in the Scene view
    /// (and in the Game view with Gizmos on. Put it on any object in the scene while tuning.
    /// Debug.DrawLine does nothing in builds, so this is safe to leave in.
    /// </summary>
    public sealed class NoiseDebugView : MonoBehaviour
    {
        private const int CircleSegments = 24;

        [SerializeField, Min(0f)] private float displayTime = 0.5f;
        [SerializeField] private Color footstepColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color dashColor = new Color(1f, 0.3f, 0.1f);
        [SerializeField] private Color alarmColor = new Color(1f, 0f, 0.6f);
        [SerializeField] private Color distractionColor = new Color(0.2f, 0.8f, 1f);

        private void OnEnable()
        {
            NoiseEvents.NoiseMade += DrawNoise;
        }

        private void OnDisable()
        {
            NoiseEvents.NoiseMade -= DrawNoise;
        }

        private void DrawNoise(NoiseEvent noise)
        {
            Color color = GetColor(noise.Kind);
            float step = 360f / CircleSegments;

            for (int i = 0; i < CircleSegments; i++)
            {
                Vector3 from = noise.Position + Quaternion.Euler(0f, step * i, 0f) * Vector3.forward * noise.Radius;
                Vector3 to = noise.Position + Quaternion.Euler(0f, step * (i + 1), 0f) * Vector3.forward * noise.Radius;
                Debug.DrawLine(from, to, color, displayTime);
            }
        }

        private Color GetColor(NoiseKind kind)
        {
            switch (kind)
            {
                case NoiseKind.Dash:
                    return dashColor;
                case NoiseKind.Alarm:
                    return alarmColor;
                case NoiseKind.Distraction:
                case NoiseKind.BodyFall:
                    return distractionColor;
                default:
                    return footstepColor;
            }
        }
    }
}
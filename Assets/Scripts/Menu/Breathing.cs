using UnityEngine;

namespace StillCursed.Menu
{
    /// <summary>A gentle rise and fall for a posed, unanimated character, so they look alive.</summary>
    public sealed class Breathing : MonoBehaviour
    {
        [Tooltip("Bones that move with each breath, such as the chest and head.")]
        [SerializeField] private Transform[] bones;
        [Tooltip("Degrees each bone tilts.")]
        [SerializeField] private float angle = 1.6f;
        [Tooltip("Breaths per second.")]
        [SerializeField, Min(0f)] private float rate = 0.22f;
        [Tooltip("The sideways axis to tilt around, in world space.")]
        [SerializeField] private Vector3 axis = Vector3.forward;

        private Quaternion[] restRotations;

        private void Awake()
        {
            restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                restRotations[i] = bones[i].localRotation;
            }
        }

        private void Update()
        {
            float wave = Mathf.Sin(Time.time * rate * Mathf.PI * 2f);
            for (int i = 0; i < bones.Length; i++)
            {
                // Start from the posed rotation every frame, so the tilt never accumulates.
                bones[i].localRotation = restRotations[i];
                bones[i].Rotate(axis, wave * angle, Space.World);
            }
        }
    }
}

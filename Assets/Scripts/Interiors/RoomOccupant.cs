using UnityEngine;

namespace StillCursed.Interiors
{
    /// <summary>
    /// Something that moves between rooms and must disappear when it's in one the player can't see,
    /// such as a guard. Only drawing is switched off: it still thinks, walks and can be heard.
    /// </summary>
    public sealed class RoomOccupant : MonoBehaviour
    {
        [Tooltip("Height above the pivot used to decide which room this is in.")]
        [SerializeField, Min(0f)] private float sampleHeight = 1f;

        public Vector3 SamplePoint => transform.position + Vector3.up * sampleHeight;
        public bool IsHidden { get; private set; }

        private Renderer[] renderers;

        private void Start()
        {
            // Start, so the character model and indicator underneath already exist.
            renderers = GetComponentsInChildren<Renderer>(true);
        }

        public void SetHidden(bool isHidden)
        {
            if (renderers == null || isHidden == IsHidden)
            {
                return;
            }

            IsHidden = isHidden;
            for (int i = 0; i < renderers.Length; i++)
            {
                // forceRenderingOff leaves 'enabled' alone, so it doesn't fight the detection indicator.
                renderers[i].forceRenderingOff = isHidden;
            }
        }
    }
}

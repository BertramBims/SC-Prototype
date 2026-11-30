using UnityEngine;

namespace StillCursed.Interiors
{
    /// <summary>
    /// One room's volume, drawn with a trigger box. Anything inside it is hidden or dimmed while
    /// the player is elsewhere. Keep the box inside the walls so the walls themselves stay visible.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Room : MonoBehaviour
    {
        public Bounds Bounds => Volume.bounds;

        /// <summary>True once the player has been in here: it then stays dimly visible.</summary>
        public bool IsDiscovered { get; private set; }

        private BoxCollider volume;
        private BoxCollider Volume => volume != null ? volume : volume = GetComponent<BoxCollider>();

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        public bool Contains(Vector3 point)
        {
            return Volume.bounds.Contains(point);
        }

        public void MarkDiscovered()
        {
            IsDiscovered = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireCube(Bounds.center, Bounds.size);
        }
#endif
    }
}

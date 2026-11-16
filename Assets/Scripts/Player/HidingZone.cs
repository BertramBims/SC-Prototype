using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// A trigger volume that conceals whoever is inside it: bushes, tall grass, curtains.
    /// It only answers "would this hide you?" - PlayerConcealment decides if you're hidden.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HidingZone : MonoBehaviour
    {
        [Tooltip("Tall grass: only hides you while crouched. Untick for a bush you can stand inside.")]
        [SerializeField] private bool requiresCrouch = true;

        [Tooltip("If unticked, moving inside the zone reveals you. Only standing perfectly still keeps you hidden.")]
        [SerializeField] private bool hidesWhileMoving = true;

        public bool RequiresCrouch => requiresCrouch;
        public bool HidesWhileMoving => hidesWhileMoving;

        /// <summary>Would someone in this zone, in this posture, be hidden?</summary>
        public bool Conceals(bool isCrouching, bool isMoving)
        {
            if(requiresCrouch && !isCrouching)
            {
                return false;
            }

            if (isMoving && !hidesWhileMoving)
            {
                return false;
            }

            return true;
        }

        // Unity calls Reset when the component is first added (or you pick Reeset in its menu).
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.25f);
            Bounds bounds = GetComponent<Collider>().bounds;
            Gizmos.DrawCube(bounds.center, bounds.size);
        }
#endif
    }
}


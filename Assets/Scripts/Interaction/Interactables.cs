using System.Collections.Generic;
using UnityEngine;

namespace StillCursed.Interaction
{
    /// <summary>
    /// Every enabled interactable registers here, so players and guards can find the nearest one
    /// without searching the scene.
    /// </summary>
    public static class Interactables
    {
        private static readonly List<IInteractable> all = new List<IInteractable>();

        public static void Register(IInteractable interactable)
        {
            all.Add(interactable);
        }

        public static void Unregister(IInteractable interactable)
        {
            all.Remove(interactable);
        }

        /// <summary>The closest one within range of the point, or null.</summary>
        public static IInteractable FindNearest(Vector3 point, float range)
        {
            IInteractable nearest = null;
            float nearestSqrDistance = range * range;

            for (int i = 0; i < all.Count; i++)
            {
                float sqrDistance = (all[i].InteractionPoint - point).sqrMagnitude;
                if (sqrDistance <= nearestSqrDistance)
                {
                    nearest = all[i];
                    nearestSqrDistance = sqrDistance;
                }
            }

            return nearest;
        }

        // Static lists survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
        }
    }
}

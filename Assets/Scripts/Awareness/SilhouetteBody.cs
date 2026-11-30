using StillCursed.Enemies;
using StillCursed.Interiors;
using UnityEngine;

namespace StillCursed.Awareness
{
    /// <summary>
    /// One guard's renderers, with its normal materials and a silhouette set to swap between.
    /// A plain class, not a component: SilhouetteSense creates one per guard at scene start,
    /// so swapping the character model needs no setup.
    /// </summary>
    public sealed class SilhouetteBody
    {
        private readonly GuardKnockout guard;
        private readonly RoomOccupant occupant;
        private readonly Renderer[] renderers;
        private readonly Material[][] normalMaterials;
        private readonly Material[][] silhouetteMaterials;
        private bool isRoomHidden;

        public bool IsShown { get; private set; }
        /// <summary>False once the guard object has been destroyed.</summary>
        public bool Exists => guard != null;
        public bool IsDown => guard.IsDown;
        public bool IsRoomHidden => occupant != null && occupant.IsHidden;
        public Vector3 Position => guard.transform.position;
        public int Layer => guard.gameObject.layer;

        public SilhouetteBody(GuardKnockout guard, Material silhouette)
        {
            this.guard = guard;
            occupant = guard.GetComponent<RoomOccupant>();

            Renderer[] all = guard.GetComponentsInChildren<Renderer>(true);
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                // The detection indicator is information, not part of the body.
                if (all[i].GetComponentInParent<DetectionIndicator>(true) == null)
                {
                    all[count++] = all[i];
                }
            }

            renderers = new Renderer[count];
            normalMaterials = new Material[count][];
            silhouetteMaterials = new Material[count][];
            for (int i = 0; i < count; i++)
            {
                renderers[i] = all[i];
                normalMaterials[i] = all[i].sharedMaterials;
                silhouetteMaterials[i] = new Material[normalMaterials[i].Length];
                for (int slot = 0; slot < silhouetteMaterials[i].Length; slot++)
                {
                    silhouetteMaterials[i][slot] = silhouette;
                }
            }
        }

        /// <summary>Draw as a silhouette, or normally. Call after InteriorView has hidden rooms.</summary>
        public void Apply(bool shouldShow)
        {
            bool hidden = IsRoomHidden;
            if (shouldShow == IsShown && hidden == isRoomHidden)
            {
                return;
            }

            IsShown = shouldShow;
            isRoomHidden = hidden;

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterials = shouldShow ? silhouetteMaterials[i] : normalMaterials[i];
                // RoomOccupant switches drawing off in unseen rooms; a silhouette overrides that.
                renderers[i].forceRenderingOff = hidden && !shouldShow;
            }
        }
    }
}

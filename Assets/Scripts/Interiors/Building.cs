using System.Collections.Generic;
using UnityEngine;

namespace StillCursed.Interiors
{
    /// <summary>
    /// A building the player can go into. Its trigger box is the footprint that counts as "indoors",
    /// its child Rooms are the floor plan, and the listed objects (roof, upper floors) disappear
    /// while the player is inside. Ground floor only for now.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Building : MonoBehaviour
    {
        [Tooltip("Everything that would block the view from above: roof, ceilings, upper floors.")]
        [SerializeField] private GameObject[] hiddenWhenInside;

        public IReadOnlyList<Room> Rooms => rooms;

        private BoxCollider footprint;
        private Room[] rooms;
        private Renderer[] coveringRenderers;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake()
        {
            footprint = GetComponent<BoxCollider>();
            rooms = GetComponentsInChildren<Room>();

            List<Renderer> renderers = new List<Renderer>();
            foreach (GameObject covering in hiddenWhenInside)
            {
                if (covering != null)
                {
                    renderers.AddRange(covering.GetComponentsInChildren<Renderer>(true));
                }
            }

            coveringRenderers = renderers.ToArray();
        }

        public bool Contains(Vector3 point)
        {
            return footprint.bounds.Contains(point);
        }

        /// <summary>The room at this point, or null (for example while standing in a doorway).</summary>
        public Room FindRoom(Vector3 point)
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i].Contains(point))
                {
                    return rooms[i];
                }
            }

            return null;
        }

        /// <summary>Take the roof off (or put it back). Colliders stay, only drawing changes.</summary>
        public void SetOpenedUp(bool isOpenedUp)
        {
            for (int i = 0; i < coveringRenderers.Length; i++)
            {
                coveringRenderers[i].forceRenderingOff = isOpenedUp;
            }
        }
    }
}

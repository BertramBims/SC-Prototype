using StillCursed.Enemies;
using StillCursed.Interiors;
using UnityEngine;

namespace StillCursed.Awareness
{
    /// <summary>
    /// Lets the player sense nearby guards they can't see: a guard within range who is in another
    /// room, under a roof or behind a wall is drawn as a silhouette. Sits on the player.
    /// </summary>
    // Runs after InteriorView, so it knows which guards were hidden this frame.
    [DefaultExecutionOrder(100)]
    public sealed class SilhouetteSense : MonoBehaviour
    {
        // Long enough to get from a guard out past any wall or roof towards the camera.
        private const float ViewCheckLength = 20f;

        [Header("References")]
        [SerializeField] private InteriorView interiorView;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Material silhouetteMaterial;

        [Header("Range")]
        [Tooltip("Guards closer than this, measured along the floor, can be sensed.")]
        [SerializeField, Min(0f)] private float range = 6f;
        [Tooltip("Extra distance before a silhouette disappears, so it doesn't flicker at the edge.")]
        [SerializeField, Min(0f)] private float rangeMargin = 0.5f;

        [Header("Behind scenery")]
        [Tooltip("What can block the camera's view of a guard.")]
        [SerializeField] private LayerMask viewBlockers = ~0;
        [Tooltip("Height on the guard that must be blocked from view.")]
        [SerializeField, Min(0f)] private float sampleHeight = 1.2f;

        private SilhouetteBody[] bodies;

        private void Start()
        {
            if (interiorView == null || worldCamera == null || silhouetteMaterial == null)
            {
                Debug.LogError($"[{nameof(SilhouetteSense)}] A reference is not assigned.", this);
                enabled = false;
                return;
            }

            // Once, at scene start. Guards spawned later would need to register themselves.
            GuardKnockout[] guards = FindObjectsByType<GuardKnockout>(FindObjectsSortMode.None);
            bodies = new SilhouetteBody[guards.Length];
            for (int i = 0; i < guards.Length; i++)
            {
                bodies[i] = new SilhouetteBody(guards[i], silhouetteMaterial);
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].Apply(ShouldShow(bodies[i]));
            }
        }

        private void OnDisable()
        {
            if (bodies == null)
            {
                return;
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                // Skip guards already destroyed, for example while the scene is unloading.
                if (bodies[i].Exists)
                {
                    bodies[i].Apply(false);
                }
            }
        }

        private bool ShouldShow(SilhouetteBody body)
        {
            if (body.IsDown)
            {
                return false;
            }

            Vector3 offset = body.Position - transform.position;
            offset.y = 0f;
            float limit = body.IsShown ? range + rangeMargin : range;
            if (offset.sqrMagnitude > limit * limit)
            {
                return false;
            }

            if (body.IsRoomHidden)
            {
                return true;
            }

            // Indoors the camera looks straight down and the roof is only switched off, not removed,
            // so a view check would hit it. The room rule above covers everything indoors.
            return !interiorView.IsIndoors && IsBlockedFromCamera(body);
        }

        private bool IsBlockedFromCamera(SilhouetteBody body)
        {
            // An orthographic camera looks along parallel lines, so "towards the camera" is -forward.
            Vector3 point = body.Position + Vector3.up * sampleHeight;
            int mask = viewBlockers & ~(1 << body.Layer) & ~(1 << gameObject.layer);
            return Physics.Raycast(point, -worldCamera.transform.forward, ViewCheckLength, mask, QueryTriggerInteraction.Ignore);
        }
    }
}

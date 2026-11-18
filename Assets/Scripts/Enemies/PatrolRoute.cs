using System;
using System.Collections.Generic;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// An ordered list of points a guard walks between. Lives on its own object in the scene,
    /// so you can move the points around without touching the guard.
    /// A route with a single point is a stationary guard post.
    /// </summary>
    public sealed class PatrolRoute : MonoBehaviour
    {
        public enum RouteMode
        {
            /// <summary>A -> B -> C -> A -> B ...</summary>
            Loop,
            /// <summary>A -> B -> C -> B -> A ...</summary>
            PingPong
        }

        [Serializable]
        public struct PatrolPoint
        {
            [Tooltip("Where to stand. Its blue arrow (forward) is where the guard looks while waiting.")]
            [SerializeField] private Transform point;
            [Tooltip("Seconds to wait here before walking on.")]
            [SerializeField, Min(0f)] private float waitTime;
            [Tooltip("Turn to face the point's forward direction while waiting.")]
            [SerializeField] private bool facePointDirection;

            public Transform Point => point;
            public float WaitTime => waitTime;
            public bool FacePointDirection => facePointDirection;
        }

        [SerializeField] private RouteMode mode = RouteMode.Loop;
        [SerializeField] private List<PatrolPoint> points = new List<PatrolPoint>();

        public int Count => points.Count;
        public RouteMode Mode => mode;

        public PatrolPoint GetPoint(int index)
        {
            return points[index];
        }

        /// <summary>
        /// The index after 'currentIndex'. For PingPong, 'direction' (+1 or -1) flips at either end,
        /// which is why it's passed by ref: the calleer keeps it between calls.
        /// </summary>
        public int GetNextIndex(int currentIndex, ref int direction)
        {
            if (points.Count <= 1)
            {
                return 0;
            }

            if (mode == RouteMode.Loop)
            {
                return (currentIndex + 1) % points.Count;
            }

            int nextIndex = currentIndex + direction;
            if (nextIndex < 0 || nextIndex >= points.Count)
            {
                direction = -direction;
                nextIndex = currentIndex + direction;
            }

            return nextIndex;
        }

        /// <summary>The point nearest to a position. Used to rejoin the route after chasing someone.</summary>
        public int GetClosestIndex(Vector3 position)
        {
            int closestIndex = 0;
            float closestSqrDistance = float.MaxValue;

            for (int i = 0; i < points.Count; i++)
            {
                Transform point = points[i].Point;
                if (point == null)
                {
                    continue;
                }

                float sqrDistance = (point.position - position).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    closestIndex = i;
                }
            }

            return closestIndex;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            for (int i = 0; i < points.Count; ++i)
            {
                if (points[i].Point == null)
                {
                    Debug.LogWarning($"[{nameof(PatrolRoute)}] '{name}' point {i} has no Transform assigned.", this);
                }
            }
        }

        private void OnDrawGizmos()
        {
            const float PointRadius = 0.2f;
            const float FacingLength = 0.8f;

            for (int i = 0; i < points.Count; ++i)
            {
                Transform point = points[i].Point;
                if (point == null )
                {
                    continue;
                }

                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(point.position, PointRadius);

                if (points[i].FacePointDirection)
                {
                    Gizmos.color = Color.blue;
                    Gizmos.DrawRay(point.position, point.forward * FacingLength);
                }

                bool isLastPoint = i == points.Count - 1;
                if (isLastPoint && mode == RouteMode.PingPong)
                {
                    continue;
                }

                Transform next = points[(i + 1) % points.Count].Point;
                if (next != null)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawLine(point.position, next.position);
                }
            }
        }
#endif
    }
}

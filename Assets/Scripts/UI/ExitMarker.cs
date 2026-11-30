using StillCursed.Mission;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>
    /// Once the papers are taken, an arrow circles the player pointing at the way out, with the
    /// distance. When the exit is on screen the arrow hovers over it instead.
    /// </summary>
    public sealed class ExitMarker : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LevelMission mission;
        [SerializeField] private Transform player;
        [SerializeField] private Transform exit;
        [SerializeField] private Camera worldCamera;
        [Tooltip("PLACEHOLDER arrow, pointing up. A child of this object.")]
        [SerializeField] private Graphic arrow;
        [SerializeField] private TMP_Text distanceLabel;

        [Header("Placement (pixels at 1080p)")]
        [Tooltip("Distance from the player. Larger than the threat arrows' ring.")]
        [SerializeField, Min(0f)] private float ringRadius = 210f;
        [SerializeField, Min(0f)] private float centreHeight = 1f;
        [Tooltip("The exit counts as on screen when at least this far from the edges.")]
        [SerializeField, Min(0f)] private float screenMargin = 140f;
        [SerializeField, Min(0f)] private float hoverHeight = 120f;
        [SerializeField, Min(0f)] private float labelOffset = 42f;

        [Header("Pulse")]
        [SerializeField, Min(0f)] private float pulseSpeed = 5f;
        [SerializeField, Range(0f, 1f)] private float pulseSize = 0.2f;

        private Canvas canvas;
        private int shownDistance = -1;

        private void Start()
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null || mission == null || player == null || exit == null || worldCamera == null
                || arrow == null || distanceLabel == null)
            {
                Debug.LogError($"[{nameof(ExitMarker)}] A reference is not assigned.", this);
                enabled = false;
                return;
            }

            SetShown(false);
        }

        // LateUpdate: the camera has moved for this frame, so the arrow doesn't trail behind.
        private void LateUpdate()
        {
            bool shouldShow = mission.HasPapers && !mission.IsOver;
            SetShown(shouldShow);
            if (!shouldShow)
            {
                return;
            }

            float scale = canvas.scaleFactor;
            Vector2 exitScreen = worldCamera.WorldToScreenPoint(exit.position);
            Vector2 position;
            Vector2 direction;

            if (IsOnScreen(exitScreen, screenMargin * scale))
            {
                float bob = Mathf.Sin(Time.unscaledTime * pulseSpeed) * 10f;
                position = exitScreen + Vector2.up * ((hoverHeight + bob) * scale);
                direction = Vector2.down;
            }
            else
            {
                Vector2 centre = worldCamera.WorldToScreenPoint(player.position + Vector3.up * centreHeight);
                direction = (exitScreen - centre).normalized;
                position = centre + direction * (ringRadius * scale);
            }

            RectTransform rect = arrow.rectTransform;
            rect.position = position;
            rect.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));
            rect.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseSize);

            // The number sits just behind the arrow and stays upright.
            distanceLabel.rectTransform.position = position - direction * (labelOffset * scale);
            ShowDistance();
        }

        private void ShowDistance()
        {
            int distance = Mathf.RoundToInt(Vector3.Distance(player.position, exit.position));
            if (distance == shownDistance)
            {
                return;
            }

            shownDistance = distance;
            distanceLabel.SetText("{0} m", distance);
        }

        private void SetShown(bool isShown)
        {
            if (arrow.gameObject.activeSelf != isShown)
            {
                arrow.gameObject.SetActive(isShown);
                distanceLabel.gameObject.SetActive(isShown);
            }
        }

        private static bool IsOnScreen(Vector2 point, float margin)
        {
            return point.x > margin && point.x < Screen.width - margin
                && point.y > margin && point.y < Screen.height - margin;
        }
    }
}

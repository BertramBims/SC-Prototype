using StillCursed.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>
    /// Arrows around the player pointing at guards that can be heard: the ones that are moving.
    /// Closer guards give bigger, brighter arrows. It shows on screen what the chainmail sound says.
    /// </summary>
    public sealed class ThreatMarkers : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Camera worldCamera;
        [Tooltip("The arrow to copy, one per guard. A child of this object, pointing up.")]
        [SerializeField] private Graphic markerTemplate;

        [Header("Hearing")]
        [Tooltip("At this distance or closer an arrow is at full strength.")]
        [SerializeField, Min(0f)] private float nearDistance = 3f;
        [Tooltip("Guards farther away than this give no arrow.")]
        [SerializeField, Min(1f)] private float farDistance = 15f;
        [Tooltip("A guard slower than this (m/s) is standing still and makes no sound.")]
        [SerializeField, Min(0f)] private float minSpeed = 0.2f;
        [Tooltip("How fast arrows fade in and out, per second.")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 4f;

        [Header("Look")]
        [Tooltip("Distance from the player to the arrows, in pixels at 1080p.")]
        [SerializeField, Min(0f)] private float ringRadius = 130f;
        [Tooltip("Height above the player's feet that the arrows circle around.")]
        [SerializeField, Min(0f)] private float centreHeight = 1f;
        [SerializeField, Range(0f, 1f)] private float farAlpha = 0.25f;
        [SerializeField, Range(0f, 1f)] private float nearAlpha = 1f;
        [SerializeField, Min(0f)] private float farScale = 0.6f;
        [SerializeField, Min(0f)] private float nearScale = 1.4f;

        private Canvas canvas;
        private GuardMotor[] motors;
        private GuardKnockout[] knockouts;
        private Graphic[] markers;
        private float[] presence;

        private void Start()
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null || player == null || worldCamera == null || markerTemplate == null)
            {
                Debug.LogError($"[{nameof(ThreatMarkers)}] A reference is not assigned.", this);
                enabled = false;
                return;
            }

            markerTemplate.gameObject.SetActive(false);
            CreateMarkers();
        }

        // LateUpdate: the camera has moved for this frame, so the arrows don't trail behind.
        private void LateUpdate()
        {
            Vector2 centre = worldCamera.WorldToScreenPoint(player.position + Vector3.up * centreHeight);

            for (int i = 0; i < motors.Length; i++)
            {
                UpdateMarker(i, centre);
            }
        }

        // One arrow per guard, made once at scene start.
        private void CreateMarkers()
        {
            motors = FindObjectsByType<GuardMotor>(FindObjectsSortMode.None);
            knockouts = new GuardKnockout[motors.Length];
            markers = new Graphic[motors.Length];
            presence = new float[motors.Length];

            for (int i = 0; i < motors.Length; i++)
            {
                knockouts[i] = motors[i].GetComponent<GuardKnockout>();
                markers[i] = Instantiate(markerTemplate, markerTemplate.transform.parent);
            }
        }

        private void UpdateMarker(int index, Vector2 centre)
        {
            Vector3 guardPosition = motors[index].transform.position;
            float distance = Vector3.Distance(player.position, guardPosition);
            float target = IsAudible(index, distance) ? 1f : 0f;

            // Unscaled: the fade still runs when an end screen freezes time.
            presence[index] = Mathf.MoveTowards(presence[index], target, fadeSpeed * Time.unscaledDeltaTime);

            Graphic marker = markers[index];
            bool shouldShow = presence[index] > 0f;
            if (marker.gameObject.activeSelf != shouldShow)
            {
                marker.gameObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            Vector2 guardScreen = worldCamera.WorldToScreenPoint(guardPosition + Vector3.up * centreHeight);
            Vector2 direction = (guardScreen - centre).normalized;
            float strength = 1f - Mathf.InverseLerp(nearDistance, farDistance, distance);

            RectTransform rect = marker.rectTransform;
            rect.position = centre + direction * (ringRadius * canvas.scaleFactor);
            // The arrow is drawn pointing up, so turn it from "up" to the direction of the guard.
            rect.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));
            rect.localScale = Vector3.one * Mathf.Lerp(farScale, nearScale, strength);
            // Fading through the CanvasRenderer avoids rebuilding the shape every frame.
            marker.canvasRenderer.SetAlpha(presence[index] * Mathf.Lerp(farAlpha, nearAlpha, strength));
        }

        private bool IsAudible(int index, float distance)
        {
            if (Time.timeScale == 0f || distance > farDistance)
            {
                return false;
            }

            if (knockouts[index] != null && knockouts[index].IsDown)
            {
                return false;
            }

            return motors[index].Velocity.sqrMagnitude > minSpeed * minSpeed;
        }
    }
}

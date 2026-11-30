using StillCursed.Player;
using UnityEngine;

namespace StillCursed.Cameras
{
    /// <summary>
    /// Orthographic follow camera with 45° yaw steps, a top-down toggle, zoom presets
    /// and bababuyyy's pixel snap (texel-grid snapping + sub-texel pan offset.
    /// 
    /// Hierarchy:
    ///     CameraRig (this)    - position = focus point, rotation = yaw only
    ///         PitchPivot      - rotates on X only
    ///             Camera      - placed 'camera'Distance' behind the pivot
    /// </summary>
    public sealed class CameraRigController : MonoBehaviour
    {
        private const int FallbackPixelRenderHeight = 360;
        private static readonly int PixelPanOffsetId = Shader.PropertyToID("_PixelPanOffset");

        [Header("References")]
        [Tooltip("What the camera follows. Usuaully the Player.")]
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform pitchPivot;
        [SerializeField] private Camera cam;

        [Header("Placement")]
        [Tooltip("How far behind the pivot the camera sits. Orthographic, so this only needs to clear the tallest geometry.")]
        [SerializeField, Min(1f)] private float cameraDistance = 30f;

        [Header("Follow")]
        [Tooltip("Higher = tighter follow. Frame-rate independent.")]
        [SerializeField, Min(0f)] private float followSharpness = 20f;

        [Header("Rotation (yaw)")]
        [SerializeField, Range(1f, 180f)] private float yawStep = 45f;
        [SerializeField] private float startYaw = 45f;
        [SerializeField, Min(0.01f)] private float rotateSmoothTime = 0.15f;

        [Header("Tilt (pitch)")]
        [SerializeField, Range(0f, 90f)] private float defaultPitch = 30f;
        [SerializeField, Range(0f, 90f)] private float topDownPitch = 90f;
        [SerializeField, Min(0.01f)] private float pitchSmoothTime = 0.2f;

        [Header("Zoom (orthographic size per preset; smaller = closer")]
        [Tooltip("Order from closest to farthest.")]
        [SerializeField] private float[] zoomPresets = { 4f, 5.5f, 7.5f };
        [SerializeField, Min(0)] private int startZoomIndex = 1;
        [SerializeField, Min(0.01f)] private float zoomSmoothTime = 0.15f;

        [Header("Pixel-perfect")]
        [SerializeField] private bool usePixelSnap = true;
        [Tooltip("Supplies the low-res render height. Falls back to 360 if empty.")]
        [SerializeField] private PixelRendererFeature pixelRendererFeature;

        /// <summary>The yaw the camera is rotating towards (snapping to yawStep).</summary>
        public float TargetYaw => targetYaw;
        public bool IsTopDown => isTopDown || isInteriorView;
        public int ZoomIndex => zoomIndex;

        private float targetYaw;
        private float currentYaw;
        private float yawVelocity;

        private bool isTopDown;
        private bool isInteriorView;
        private float currentPitch;
        private float pitchVelocity;

        private int zoomIndex;
        private float currentZoom;
        private float zoomVelocity;

        private Vector3 focusPosition;

        private void Awake()
        {
            if (cam == null || pitchPivot == null)
            {
                Debug.LogError($"[{nameof(CameraRigController)}] Camera or PitchPivot is not assigned.", this);
                enabled = false;
                return;
            }

            cam.orthographic = true;
            cam.transform.localPosition = new Vector3(0f, 0f, -cameraDistance);
            cam.transform.localRotation = Quaternion.identity;

            targetYaw = startYaw;
            currentYaw = startYaw;
            currentPitch = defaultPitch;
            zoomIndex = Mathf.Clamp(startZoomIndex, 0, zoomPresets.Length - 1);
            currentZoom = zoomPresets[zoomIndex];

            focusPosition = target != null ? target.position : transform.position;

            ApplyRotation();
            cam.orthographicSize = currentZoom;
            transform.position = focusPosition;
        }

        private void OnEnable()
        {
            if (input == null)
            {
                return;
            }

            input.CameraRotatePressed += HandleRotate;
            input.TopDownToggled += HandleToggleTopDown;
            input.ZoomStepped += HandleZoomStepped;
            input.ZoomCycled += HandleZoomCycled;
        }

        private void OnDisable()
        {
            if (input == null)
            {
                return;
            }

            input.CameraRotatePressed -= HandleRotate;
            input.TopDownToggled -= HandleToggleTopDown;
            input.ZoomStepped -= HandleZoomStepped;
            input.ZoomCycled -= HandleZoomCycled;
        }

        private void LateUpdate()
        {
            // Unscaled: the camera stays responsive even when gameplay time is slowed (Ether mode).
            float deltaTIme = Time.unscaledDeltaTime;

            UpdateRotation(deltaTIme);
            UpdateZoom(deltaTIme);
            UpdateFollow(deltaTIme);
            ApplyPosition();
        }

        /// <summary>Jump straight to the target with no smoothing (respawn, teleport, scene load).</summary>
        public void SnapToTarget()
        {
            if (target != null)
            {
                focusPosition = target.position;
            }
        }

        /// <summary>Forces the bird's-eye view while indoors; the player's own tilt choice returns afterwards.</summary>
        public void SetInteriorView(bool isInside)
        {
            isInteriorView = isInside;
        }

        private void HandleRotate(int direction)
        {
            targetYaw += direction * yawStep;
        }

        private void HandleToggleTopDown()
        {
            isTopDown = !isTopDown;
        }

        /// <param name="direction">+1 zooms in (closer), -1 zooms out.</param>
        private void HandleZoomStepped(int direction)
        {
            // Presets run close => far, so zooming in means a lower index.
            zoomIndex = Mathf.Clamp(zoomIndex - direction, 0, zoomPresets.Length - 1);
        }

        private void HandleZoomCycled()
        {
            zoomIndex = (zoomIndex + 1) % zoomPresets.Length;
        }

        private void UpdateRotation(float deltaTime)
        {
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, rotateSmoothTime, Mathf.Infinity, deltaTime);

            float targetPitch = IsTopDown ? topDownPitch : defaultPitch;
            currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, pitchSmoothTime, Mathf.Infinity, deltaTime);

            ApplyRotation();
        }

        private void ApplyRotation()
        {
            // Yaw and pitch live on separate transforms so the rig itself never pitches.
            // That keeps its Y rotation clean for player movement, even at 90° top-down.
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
            pitchPivot.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
        }

        private void UpdateZoom(float deltaTime)
        {
            float targetZoom = zoomPresets[zoomIndex];
            currentZoom = Mathf.SmoothDamp(currentZoom, targetZoom, ref zoomVelocity, zoomSmoothTime, Mathf.Infinity, deltaTime);
            cam.orthographicSize = currentZoom;
        }

        private void UpdateFollow(float deltaTime)
        {
            if (target == null)
            {
                return;
            }

            // Closes the same fraction of the gap per second, whatever the frame rate.
            float t = 1f - Mathf.Exp(-followSharpness * deltaTime);
            focusPosition = Vector3.Lerp(focusPosition, target.position, t);
        }

        private void ApplyPosition()
        {
            if (!usePixelSnap)
            {
                transform.position = focusPosition;
                Shader.SetGlobalVector(PixelPanOffsetId, Vector4.zero);
                return;
            }

            ApplyPixelSnappedPosition();
        }

        private void ApplyPixelSnappedPosition()
        {
            float viewHeight = cam.orthographicSize * 2f;
            float texelSize = viewHeight / GetPixelRenderHeight();

            // Focus point in the camera's own space: x = screen right, y = screen up.
            Vector3 local = cam.transform.InverseTransformPoint(focusPosition);
            float snappedX = Mathf.Round(local.x / texelSize) * texelSize;
            float snappedY = Mathf.Round(local.y / texelSize) * texelSize;

            // Move the rig only in the whole texels, so the low-res image never shifts by a fraction of a pixel.
            transform.position = cam.transform.TransformPoint(new Vector3(snappedX, snappedY, local.z));

            // Hand the leftover sub-texel error to the upscale shader so motion still looks smooth.
            Vector4 uvOffset = new Vector4(
                (local.x - snappedX) / (viewHeight * cam.aspect),
                (local.y - snappedY) / viewHeight,
                0f,
                0f);
            Shader.SetGlobalVector(PixelPanOffsetId, uvOffset);
        }

        private int GetPixelRenderHeight()
        {
            return pixelRendererFeature != null ? pixelRendererFeature.settings.height : FallbackPixelRenderHeight;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (zoomPresets == null || zoomPresets.Length == 0)
            {
                zoomPresets = new[] { 5f }; 
            }

            for (int i = 0; i < zoomPresets.Length; i++)
            {
                zoomPresets[i] = Mathf.Max(0.1f, zoomPresets[i]);
            }

            startZoomIndex = Mathf.Clamp(startZoomIndex, 0, zoomPresets.Length - 1);
        }
#endif
    }
}


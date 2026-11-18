using TMPro;
using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// PLACEHOLDER UI: a "?" above the guard's head that turns from white to yellow as the meter fills,
    /// and a red "!" when Alert. Hidden when the guard is calm. Replace the text with drawn icons later.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public sealed class DetectionIndicator : MonoBehaviour
    {
        private const string SuspiciousSymbol = "?";
        private const string AlertSymbol = "!";
        private const float VisibleThreshold = 0.01f;

        [SerializeField] private GuardAwareness awareness;
        [SerializeField] private GuardBrain brain;

        [Header("Colours")]
        [SerializeField] private Color calmColor = Color.white;
        [SerializeField] private Color suspiciousColor = Color.yellow;
        [SerializeField] private Color alertColor = Color.red;

        private TextMeshPro label;
        private Transform cameraTransform;
        private string currentSymbol;

        private void Awake()
        {
            label = GetComponent<TextMeshPro>();
        }

        private void Start()
        {
            // Cached once: Camera.main searches the scene every time it's called.
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                cameraTransform = mainCamera.transform;
            }
        }

        private void LateUpdate()
        {
            bool isAlert = brain.State == GuardState.Alert;
            bool shouldShow = isAlert || awareness.Value > VisibleThreshold;

            label.enabled = shouldShow;
            if (!shouldShow)
            {
                return;
            }

            SetSymbol(isAlert ? AlertSymbol : SuspiciousSymbol);
            label.color = isAlert ? alertColor : Color.Lerp(calmColor, suspiciousColor, awareness.Value);

            // Billboard: always face the camera.
            if (cameraTransform != null)
            {
                transform.rotation = cameraTransform.rotation;
            }
        }

        private void SetSymbol(string symbol)
        {
            // Changing TextMeshPro text rebuilds its mesh, so only do it when the symbol actually changes.
            if (symbol == currentSymbol)
            {
                return;
            }

            currentSymbol = symbol;
            label.text = symbol;
        }
    }
}
using StillCursed.Interaction;
using StillCursed.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>
    /// Shows a button prompt above whatever the player can interact with. The button follows the
    /// device in use: the blue X on a gamepad, the key on keyboard. PLACEHOLDER visuals.
    /// </summary>
    public sealed class InteractPrompt : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera worldCamera;
        [Tooltip("The part that is shown, hidden and moved. A child of this object.")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image glyphBackground;
        [SerializeField] private TMP_Text glyphLabel;
        [SerializeField] private TMP_Text promptLabel;

        [Header("Gamepad button")]
        [SerializeField] private string gamepadGlyph = "X";
        [SerializeField] private Sprite gamepadShape;
        [SerializeField] private Color gamepadColor = new Color(0.16f, 0.43f, 0.9f);

        [Header("Keyboard key")]
        [SerializeField] private string keyboardGlyph = "F";
        [Tooltip("Leave empty for a plain square.")]
        [SerializeField] private Sprite keyboardShape;
        [SerializeField] private Color keyboardColor = new Color(0.3f, 0.3f, 0.34f);

        [Header("Placement")]
        [Tooltip("Pixels above the interaction point, at 1080p.")]
        [SerializeField] private float screenOffset = 90f;

        private Canvas canvas;
        private string shownText;
        private bool isShowingGamepad;
        private bool hasGlyph;

        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>();

            if (interactor == null || input == null || worldCamera == null || panel == null)
            {
                Debug.LogError($"[{nameof(InteractPrompt)}] A reference is not assigned.", this);
                enabled = false;
                return;
            }

            panel.gameObject.SetActive(false);
        }

        // LateUpdate: the camera has moved for this frame, so the prompt doesn't trail behind.
        private void LateUpdate()
        {
            IInteractable focus = interactor.Focus;
            bool shouldShow = focus != null;

            if (panel.gameObject.activeSelf != shouldShow)
            {
                panel.gameObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            UpdateGlyph();
            UpdateText(focus.Prompt);
            UpdatePosition(focus.InteractionPoint);
        }

        private void UpdateGlyph()
        {
            if (hasGlyph && isShowingGamepad == input.IsUsingGamepad)
            {
                return;
            }

            hasGlyph = true;
            isShowingGamepad = input.IsUsingGamepad;

            glyphLabel.text = isShowingGamepad ? gamepadGlyph : keyboardGlyph;
            glyphBackground.sprite = isShowingGamepad ? gamepadShape : keyboardShape;
            glyphBackground.color = isShowingGamepad ? gamepadColor : keyboardColor;
        }

        private void UpdateText(string text)
        {
            // Changing TextMeshPro text rebuilds its mesh, so only do it when the text changes.
            if (text == shownText)
            {
                return;
            }

            shownText = text;
            promptLabel.text = text;
        }

        private void UpdatePosition(Vector3 worldPoint)
        {
            Vector3 screenPoint = worldCamera.WorldToScreenPoint(worldPoint);
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            panel.position = new Vector3(screenPoint.x, screenPoint.y + screenOffset * scale, 0f);
        }
    }
}

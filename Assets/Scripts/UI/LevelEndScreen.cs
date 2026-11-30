using StillCursed.Mission;
using StillCursed.Player;
using TMPro;
using UnityEngine;

namespace StillCursed.UI
{
    /// <summary>The full-screen message for being caught or escaping. All wording is PLACEHOLDER.</summary>
    public sealed class LevelEndScreen : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LevelMission mission;
        [SerializeField] private PlayerInputReader input;
        [Tooltip("The part that is shown and hidden. A child of this object.")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text detailLabel;
        [SerializeField] private TMP_Text continueLabel;

        [Header("PLACEHOLDER wording")]
        [SerializeField] private string caughtTitle = "PLACEHOLDER: caught";
        [SerializeField] private string escapedTitle = "PLACEHOLDER: escaped";
        [SerializeField] private string unseenResult = "PLACEHOLDER: never seen";
        [SerializeField] private string spottedResult = "PLACEHOLDER: you were seen";
        [SerializeField] private string gamepadContinue = "PLACEHOLDER: X to play again, Start for the menu";
        [SerializeField] private string keyboardContinue = "PLACEHOLDER: F to play again, Esc for the menu";

        private bool isWaitingForInput;
        private bool isShowingGamepad;

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            mission.Caught += HandleCaught;
            mission.Completed += HandleCompleted;
            mission.ReadyToRestart += HandleReadyToRestart;
        }

        private void OnDisable()
        {
            mission.Caught -= HandleCaught;
            mission.Completed -= HandleCompleted;
            mission.ReadyToRestart -= HandleReadyToRestart;
        }

        private void Update()
        {
            // Keeps the button name right if the player switches device on this screen.
            if (isWaitingForInput && isShowingGamepad != input.IsUsingGamepad)
            {
                ShowContinueText();
            }
        }

        private void HandleCaught()
        {
            Show(caughtTitle, string.Empty);
        }

        private void HandleCompleted()
        {
            Show(escapedTitle, mission.WasSpotted ? spottedResult : unseenResult);
        }

        private void HandleReadyToRestart()
        {
            isWaitingForInput = true;
            ShowContinueText();
        }

        private void Show(string title, string detail)
        {
            titleLabel.text = title;
            detailLabel.text = detail;
            continueLabel.text = string.Empty;
            panel.SetActive(true);
        }

        private void ShowContinueText()
        {
            isShowingGamepad = input.IsUsingGamepad;
            continueLabel.text = isShowingGamepad ? gamepadContinue : keyboardContinue;
        }
    }
}

using StillCursed.Mission;
using StillCursed.Player;
using StillCursed.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>
    /// Pause on Start / Escape: resume, restart, turn tips on or off, or go to the main menu.
    /// The public methods are wired to the buttons in the Inspector. All wording is PLACEHOLDER.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private LevelMission mission;
        [Tooltip("The part that is shown and hidden. A child of this object.")]
        [SerializeField] private GameObject panel;
        [Tooltip("Selected when the menu opens, so a gamepad can use it at once.")]
        [SerializeField] private Selectable firstButton;
        [SerializeField] private TMP_Text tipsButtonLabel;

        [Header("Scenes")]
        [SerializeField] private string mainMenuScene = "MainMenu";

        [Header("PLACEHOLDER wording")]
        [SerializeField] private string tipsOnText = "PLACEHOLDER: tips on";
        [SerializeField] private string tipsOffText = "PLACEHOLDER: tips off";

        private bool isPaused;
        private float timeScaleBeforePause = 1f;

        private void Awake()
        {
            panel.SetActive(false);
        }

        private void OnEnable()
        {
            input.PausePressed += HandlePausePressed;
        }

        private void OnDisable()
        {
            input.PausePressed -= HandlePausePressed;
        }

        private void OnDestroy()
        {
            // Never leave the game frozen, for example when leaving for the main menu.
            if (isPaused)
            {
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            // Clicking empty space deselects everything, which would strand a gamepad.
            if (isPaused && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                firstButton.Select();
            }
        }

        public void Resume()
        {
            if (!isPaused)
            {
                return;
            }

            isPaused = false;
            panel.SetActive(false);
            // A pause during a hit-stop should not leave the game slowed afterwards.
            Time.timeScale = timeScaleBeforePause < 1f ? 1f : timeScaleBeforePause;
            input.SetPaused(false);
        }

        public void RestartLevel()
        {
            LeaveTo(SceneManager.GetActiveScene().name);
        }

        public void OpenMainMenu()
        {
            LeaveTo(mainMenuScene);
        }

        public void ToggleTips()
        {
            TutorialTips.AreEnabled = !TutorialTips.AreEnabled;
            ShowTipsLabel();
        }

        private void HandlePausePressed()
        {
            if (isPaused)
            {
                Resume();
                return;
            }

            // On the win screen, Pause is the way out. The caught screen restarts by itself.
            if (mission.IsOver)
            {
                if (mission.IsCompleted)
                {
                    OpenMainMenu();
                }

                return;
            }

            isPaused = true;
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0f;
            input.SetPaused(true);
            panel.SetActive(true);
            ShowTipsLabel();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            firstButton.Select();
        }

        private void ShowTipsLabel()
        {
            if (tipsButtonLabel != null)
            {
                tipsButtonLabel.text = TutorialTips.AreEnabled ? tipsOnText : tipsOffText;
            }
        }

        private void LeaveTo(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}

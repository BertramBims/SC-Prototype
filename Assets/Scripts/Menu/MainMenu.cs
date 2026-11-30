using StillCursed.Tutorial;
using StillCursed.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StillCursed.Menu
{
    /// <summary>
    /// The main menu: play by day, play by night, or quit. The public methods are wired to the
    /// buttons in the Inspector.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private static readonly int PixelPanOffsetId = Shader.PropertyToID("_PixelPanOffset");

        [SerializeField] private string levelScene = "Level_Compound";
        [Tooltip("Selected at start, so a gamepad can use the menu at once.")]
        [SerializeField] private Selectable firstButton;

        private bool isLoading;

        private void Awake()
        {
            // The level leaves these behind: a frozen clock, and the pixel camera's sub-pixel offset.
            Time.timeScale = 1f;
            Shader.SetGlobalVector(PixelPanOffsetId, Vector4.zero);
        }

        private void Start()
        {
            firstButton.Select();
        }

        private void Update()
        {
            // Clicking empty space deselects everything, which would strand a gamepad.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                firstButton.Select();
            }
        }

        public void PlayDay()
        {
            Play(false);
        }

        public void PlayNight()
        {
            Play(true);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Play(bool isNight)
        {
            // A second press while the level loads would start it twice.
            if (isLoading)
            {
                return;
            }

            isLoading = true;
            GameSettings.IsNight = isNight;
            TutorialTips.ResetProgress();
            SceneManager.LoadScene(levelScene);
        }
    }
}

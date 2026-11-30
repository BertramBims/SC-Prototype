using StillCursed.Mission;
using StillCursed.Player;
using StillCursed.Stealth;
using TMPro;
using UnityEngine;

namespace StillCursed.Tutorial
{
    /// <summary>
    /// Fades in one tip at a time and waits for the player to try it, without pausing the game.
    /// Tips tied to a situation (a bush, a door) jump the queue when it comes up.
    /// Finished tips stay finished across level restarts, so being caught doesn't repeat them.
    /// </summary>
    public sealed class TutorialTips : MonoBehaviour
    {
        private const int MaxTips = 32;
        // Seconds of walking input that count as having tried moving.
        private const float MoveGoalSeconds = 1.2f;

        private static readonly bool[] done = new bool[MaxTips];

        /// <summary>Switched off from the pause menu.</summary>
        public static bool AreEnabled { get; set; } = true;

        [Header("Player")]
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerCrouch crouch;
        [SerializeField] private PlayerDash dash;
        [SerializeField] private PlayerRanged ranged;
        [SerializeField] private PlayerAmmo ammo;
        [SerializeField] private PlayerConcealment concealment;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private LevelMission mission;

        [Header("Display")]
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;
        [Tooltip("Tinted briefly when a tip is completed.")]
        [SerializeField] private UnityEngine.UI.Graphic background;
        [SerializeField] private Color completedColor = new Color(0.12f, 0.4f, 0.18f, 0.9f);

        [Header("Timing (seconds)")]
        [SerializeField, Min(0f)] private float startDelay = 1.5f;
        [SerializeField, Min(0f)] private float gapBetweenTips = 0.8f;
        [Tooltip("A tip stays at least this long, so it can be read even if done at once.")]
        [SerializeField, Min(0f)] private float minimumTime = 1.5f;
        [SerializeField, Min(0.01f)] private float fadeTime = 0.35f;
        [SerializeField, Min(0f)] private float completedTime = 0.7f;

        [Header("PLACEHOLDER tips, in order")]
        [SerializeField] private TutorialTip[] tips =
        {
            new TutorialTip("PLACEHOLDER: Left Stick to move", "PLACEHOLDER: WASD to move", TipTrigger.InTurn, TipGoal.Move, 0f),
            new TutorialTip("PLACEHOLDER: D-Pad Left / Right to rotate the camera", "PLACEHOLDER: Q / E to rotate the camera", TipTrigger.InTurn, TipGoal.RotateCamera, 20f),
            new TutorialTip("PLACEHOLDER: D-Pad Down to zoom, D-Pad Up to look from above", "PLACEHOLDER: Scroll to zoom, R to look from above", TipTrigger.InTurn, TipGoal.ZoomOrTopView, 15f),
            new TutorialTip("PLACEHOLDER: B to crouch. Crouching is quiet", "PLACEHOLDER: C to crouch. Crouching is quiet", TipTrigger.InTurn, TipGoal.Crouch, 20f),
            new TutorialTip("PLACEHOLDER: A to dash. Dashing is loud", "PLACEHOLDER: Left Shift to dash. Dashing is loud", TipTrigger.InTurn, TipGoal.Dash, 15f),
            new TutorialTip("PLACEHOLDER: Push the Right Stick to aim, RB to shoot", "PLACEHOLDER: Hold Right Mouse to aim, Left Mouse to shoot", TipTrigger.InTurn, TipGoal.Shoot, 25f),
            new TutorialTip("PLACEHOLDER: Arrows around you point to guards you can hear", "PLACEHOLDER: Arrows around you point to guards you can hear", TipTrigger.InTurn, TipGoal.Read, 7f),
            new TutorialTip("PLACEHOLDER: Crouch in a bush to hide", "PLACEHOLDER: Crouch in a bush to hide", TipTrigger.InHidingPlace, TipGoal.Hide, 12f),
            new TutorialTip("PLACEHOLDER: You carry five bolts. Walk over one to take it back", "PLACEHOLDER: You carry five bolts. Walk over one to take it back", TipTrigger.BoltSpent, TipGoal.CollectBolt, 12f),
            new TutorialTip("PLACEHOLDER: X to use", "PLACEHOLDER: F to use", TipTrigger.NearInteractable, TipGoal.Interact, 10f),
            new TutorialTip("PLACEHOLDER: Follow the green arrow to get out", "PLACEHOLDER: Follow the green arrow to get out", TipTrigger.HasPapers, TipGoal.Read, 8f)
        };

        private int current = -1;
        private float shownSince;
        private float nextTipTime;
        private float closeTime;
        private bool isClosing;
        private float walkedSeconds;
        private bool isGoalMet;
        private bool shownGamepad;
        private int lastAmmo;
        private Color normalColor;

        /// <summary>Start the tutorial over, for a new game from the main menu.</summary>
        public static void ResetProgress()
        {
            System.Array.Clear(done, 0, done.Length);
        }

        private void Awake()
        {
            normalColor = background != null ? background.color : Color.black;
            panel.alpha = 0f;
        }

        private void OnEnable()
        {
            input.CameraRotatePressed += HandleRotate;
            input.ZoomStepped += HandleZoomStepped;
            input.ZoomCycled += HandleZoomCycled;
            input.TopDownToggled += HandleTopDown;
            input.InteractPressed += HandleInteract;
            crouch.CrouchChanged += HandleCrouch;
            dash.DashStarted += HandleDash;
            ranged.Fired += HandleFired;
            ammo.Changed += HandleAmmo;
        }

        private void OnDisable()
        {
            input.CameraRotatePressed -= HandleRotate;
            input.ZoomStepped -= HandleZoomStepped;
            input.ZoomCycled -= HandleZoomCycled;
            input.TopDownToggled -= HandleTopDown;
            input.InteractPressed -= HandleInteract;
            crouch.CrouchChanged -= HandleCrouch;
            dash.DashStarted -= HandleDash;
            ranged.Fired -= HandleFired;
            ammo.Changed -= HandleAmmo;
        }

        private void Start()
        {
            lastAmmo = ammo.Count;
            nextTipTime = Time.time + startDelay;
        }

        private void Update()
        {
            // Hidden while paused or on an end screen, without losing its place.
            bool isHidden = !AreEnabled || mission.IsOver || Time.timeScale == 0f;
            if (isHidden)
            {
                panel.alpha = 0f;
                return;
            }

            InterruptIfNeeded();

            if (current < 0)
            {
                Fade(0f);
                if (Time.time >= nextTipTime)
                {
                    ShowNext();
                }

                return;
            }

            UpdateCurrent();
        }

        private void UpdateCurrent()
        {
            TutorialTip tip = tips[current];

            if (shownGamepad != input.IsUsingGamepad)
            {
                ShowText(tip);
            }

            if (isClosing)
            {
                bool isFinished = Time.time >= closeTime;
                Fade(isFinished ? 0f : 1f);
                if (isFinished && panel.alpha <= 0f)
                {
                    current = -1;
                    nextTipTime = Time.time + gapBetweenTips;
                }

                return;
            }

            Fade(1f);
            CheckContinuousGoals(tip.Goal);

            float shownFor = Time.time - shownSince;
            bool hasTimedOut = tip.MaxSeconds > 0f && shownFor >= tip.MaxSeconds;
            if ((isGoalMet && shownFor >= minimumTime) || hasTimedOut)
            {
                Complete();
            }
        }

        // A situation tip replaces an everyday one as soon as its moment comes.
        private void InterruptIfNeeded()
        {
            if (current >= 0 && (isClosing || tips[current].Trigger != TipTrigger.InTurn))
            {
                return;
            }

            for (int i = 0; i < tips.Length && i < MaxTips; i++)
            {
                if (!done[i] && tips[i].Trigger != TipTrigger.InTurn && IsTriggered(tips[i].Trigger))
                {
                    if (i != current)
                    {
                        // A tip done in the same moment it's replaced still counts.
                        if (current >= 0 && isGoalMet)
                        {
                            done[current] = true;
                        }

                        Show(i);
                    }

                    return;
                }
            }
        }

        private void ShowNext()
        {
            for (int i = 0; i < tips.Length && i < MaxTips; i++)
            {
                if (!done[i] && tips[i].Trigger == TipTrigger.InTurn)
                {
                    Show(i);
                    return;
                }
            }
        }

        private void Show(int index)
        {
            current = index;
            shownSince = Time.time;
            isClosing = false;
            isGoalMet = false;
            walkedSeconds = 0f;
            if (background != null)
            {
                background.color = normalColor;
            }

            ShowText(tips[index]);
        }

        private void ShowText(TutorialTip tip)
        {
            shownGamepad = input.IsUsingGamepad;
            label.text = shownGamepad ? tip.GamepadText : tip.KeyboardText;
        }

        private void Complete()
        {
            done[current] = true;
            isClosing = true;
            closeTime = Time.time + (isGoalMet ? completedTime : 0f);
            if (isGoalMet && background != null)
            {
                background.color = completedColor;
            }
        }

        private void Fade(float target)
        {
            panel.alpha = Mathf.MoveTowards(panel.alpha, target, Time.unscaledDeltaTime / fadeTime);
        }

        private void CheckContinuousGoals(TipGoal goal)
        {
            if (goal == TipGoal.Move && movement.IsMoving)
            {
                walkedSeconds += Time.deltaTime;
                isGoalMet |= walkedSeconds >= MoveGoalSeconds;
            }

            if (goal == TipGoal.Hide)
            {
                isGoalMet |= concealment.IsHidden;
            }
        }

        private bool IsTriggered(TipTrigger trigger)
        {
            switch (trigger)
            {
                case TipTrigger.InHidingPlace:
                    return concealment.IsInHidingZone;
                case TipTrigger.BoltSpent:
                    return ammo.Count < ammo.Max;
                case TipTrigger.NearInteractable:
                    return interactor.Focus != null;
                case TipTrigger.HasPapers:
                    return mission.HasPapers;
                default:
                    return false;
            }
        }

        private void Meet(TipGoal goal)
        {
            if (current >= 0 && !isClosing && tips[current].Goal == goal)
            {
                isGoalMet = true;
            }
        }

        private void HandleRotate(int direction) => Meet(TipGoal.RotateCamera);
        private void HandleZoomStepped(int direction) => Meet(TipGoal.ZoomOrTopView);
        private void HandleZoomCycled() => Meet(TipGoal.ZoomOrTopView);
        private void HandleTopDown() => Meet(TipGoal.ZoomOrTopView);
        private void HandleInteract() => Meet(TipGoal.Interact);
        private void HandleCrouch(bool isCrouching) => Meet(TipGoal.Crouch);
        private void HandleDash() => Meet(TipGoal.Dash);
        private void HandleFired() => Meet(TipGoal.Shoot);

        private void HandleAmmo()
        {
            if (ammo.Count > lastAmmo)
            {
                Meet(TipGoal.CollectBolt);
            }

            lastAmmo = ammo.Count;
        }

        // Static fields survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetProgress();
            AreEnabled = true;
        }
    }
}

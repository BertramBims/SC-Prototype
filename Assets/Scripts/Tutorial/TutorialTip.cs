using System;
using UnityEngine;

namespace StillCursed.Tutorial
{
    /// <summary>One tip: its wording per device, when it appears and what completes it.</summary>
    [Serializable]
    public sealed class TutorialTip
    {
        [Tooltip("PLACEHOLDER wording for gamepad.")]
        [SerializeField, TextArea] private string gamepadText;
        [Tooltip("PLACEHOLDER wording for keyboard and mouse.")]
        [SerializeField, TextArea] private string keyboardText;
        [SerializeField] private TipTrigger trigger;
        [SerializeField] private TipGoal goal;
        [Tooltip("The tip gives up after this many seconds. 0 = waits until done.")]
        [SerializeField, Min(0f)] private float maxSeconds;

        public TutorialTip(string gamepadText, string keyboardText, TipTrigger trigger, TipGoal goal, float maxSeconds)
        {
            this.gamepadText = gamepadText;
            this.keyboardText = keyboardText;
            this.trigger = trigger;
            this.goal = goal;
            this.maxSeconds = maxSeconds;
        }

        public string GamepadText => gamepadText;
        public string KeyboardText => keyboardText;
        public TipTrigger Trigger => trigger;
        public TipGoal Goal => goal;
        public float MaxSeconds => maxSeconds;
    }
}

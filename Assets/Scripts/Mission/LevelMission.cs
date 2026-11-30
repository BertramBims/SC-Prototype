using System;
using System.Collections;
using StillCursed.Enemies;
using StillCursed.Player;
using StillCursed.Stealth;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StillCursed.Mission
{
    /// <summary>
    /// The rules of a level: take the papers, then reach the exit. Getting caught restarts it.
    /// Also tracks the optional objective of never being spotted. It draws nothing; the UI listens.
    /// </summary>
    public sealed class LevelMission : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private StealthTarget player;
        [SerializeField] private PlayerInputReader input;

        [Header("Timing (real seconds)")]
        [Tooltip("How long the caught screen shows before the level restarts.")]
        [SerializeField, Min(0f)] private float restartDelay = 2f;
        [Tooltip("Pause before the win screen accepts a button, so it isn't skipped by accident.")]
        [SerializeField, Min(0f)] private float confirmDelay = 1f;

        /// <summary>An objective changed: papers taken, or the player was spotted.</summary>
        public event Action Changed;
        public event Action Caught;
        public event Action Completed;
        /// <summary>The win screen now accepts Interact to play again.</summary>
        public event Action ReadyToRestart;

        public bool HasPapers { get; private set; }
        /// <summary>True once any guard has gone Alert. Suspicion alone doesn't count.</summary>
        public bool WasSpotted { get; private set; }
        public bool IsOver { get; private set; }
        /// <summary>True if the level ended in an escape.</summary>
        public bool IsCompleted { get; private set; }

        private GuardBrain[] guards;

        private void Awake()
        {
            // Once, at scene start. Guards spawned later would need to register themselves.
            guards = FindObjectsByType<GuardBrain>(FindObjectsSortMode.None);

            if (player == null || input == null)
            {
                Debug.LogError($"[{nameof(LevelMission)}] Player or input is not assigned.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            player.Caught += HandleCaught;
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i].StateChanged += HandleGuardStateChanged;
            }
        }

        private void OnDisable()
        {
            player.Caught -= HandleCaught;
            input.InteractPressed -= Restart;
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i].StateChanged -= HandleGuardStateChanged;
            }
        }

        private void OnDestroy()
        {
            // Never leave the game frozen, for example when Play mode stops on an end screen.
            Time.timeScale = 1f;
        }

        public void CollectPapers()
        {
            if (IsOver || HasPapers)
            {
                return;
            }

            HasPapers = true;
            Changed?.Invoke();
        }

        /// <summary>Called by the exit. Only finishes the level if the player has the papers.</summary>
        public void TryEscape()
        {
            if (IsOver || !HasPapers)
            {
                return;
            }

            EndLevel();
            IsCompleted = true;
            input.SetConfirmOnlyInput();
            Completed?.Invoke();
            StartCoroutine(AllowRestart());
        }

        private void HandleCaught()
        {
            // Several guards can reach the player at once; only the first one counts.
            if (IsOver)
            {
                return;
            }

            EndLevel();
            input.SetGameplayInputEnabled(false);
            Caught?.Invoke();
            StartCoroutine(RestartAfterDelay());
        }

        private void HandleGuardStateChanged(GuardState state)
        {
            if (IsOver || WasSpotted || state != GuardState.Alert)
            {
                return;
            }

            WasSpotted = true;
            Changed?.Invoke();
        }

        private void EndLevel()
        {
            IsOver = true;
            // Freezes guards and animation. The waits below use real time, so they still run.
            Time.timeScale = 0f;
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSecondsRealtime(restartDelay);
            Restart();
        }

        private IEnumerator AllowRestart()
        {
            yield return new WaitForSecondsRealtime(confirmDelay);
            input.InteractPressed += Restart;
            ReadyToRestart?.Invoke();
        }

        // Reloading the scene resets everything at once: guards, doors, rooms and objectives.
        private void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

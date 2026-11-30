using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// Answers one question for music and effects: are the guards after the player right now?
    /// True while any guard is Alert, held a little longer, and kept up while they search afterwards.
    /// </summary>
    public sealed class CombatState : MonoBehaviour
    {
        [Tooltip("Seconds combat lasts after the last guard stops being Alert.")]
        [SerializeField, Min(0f)] private float holdTime = 6f;

        public bool IsInCombat { get; private set; }

        private GuardBrain[] guards;
        private float holdUntil = float.NegativeInfinity;

        private void Start()
        {
            // Once, at scene start. Guards spawned later would need to register themselves.
            guards = FindObjectsByType<GuardBrain>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (IsAnyGuardInState(GuardState.Alert))
            {
                // Unscaled: hit-stop and end screens don't stretch the timer.
                holdUntil = Time.unscaledTime + holdTime;
            }

            bool isSearchingAfterCombat = IsInCombat && IsAnyGuardInState(GuardState.Search);
            IsInCombat = Time.unscaledTime < holdUntil || isSearchingAfterCombat;
        }

        /// <summary>Forget the fight at once, for example when the player respawns.</summary>
        public void Calm()
        {
            holdUntil = float.NegativeInfinity;
            IsInCombat = false;
        }

        // Downed guards have their brain switched off, so they no longer count.
        private bool IsAnyGuardInState(GuardState state)
        {
            for (int i = 0; i < guards.Length; i++)
            {
                if (guards[i].isActiveAndEnabled && guards[i].State == state)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

using System;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// The player's action state machine: makes sure only one exclusive action (dash, vault,
    /// takedown...) runs at a time. Feature scripts ask TryBegin before starting and call End when done.
    /// Locomotion (idle / walk / crouch) is a separate layer and lives in PlayerMovement.
    /// </summary>
    public sealed class PlayerActionController : MonoBehaviour
    {
        public event Action<PlayerAction> ActionChanged;

        public PlayerAction Current { get; private set; } = PlayerAction.None;
        public bool IsBusy => Current != PlayerAction.None;

        /// <summary>Start an action. Fails if another action is already running.</summary>
        public bool TryBegin(PlayerAction action)
        {
            if (action == PlayerAction.None || IsBusy)
            {
                return false;
            }

            SetCurrent(action);
            return true;
        }

        /// <summary>End an action. Ignored if that action isn't the one running.</summary>
        public void End(PlayerAction action)
        {
            // Protects against a script ending an action it no longer owns.
            if (Current != action)
            {
                return;
            }

            SetCurrent(PlayerAction.None);
        }

        private void SetCurrent(PlayerAction action)
        {
            Current = action;
            ActionChanged?.Invoke(Current);
        }
    }

}

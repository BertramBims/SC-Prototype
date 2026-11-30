using StillCursed.Interaction;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// Uses the nearest interactable in reach when Interact is pressed. It doesn't know what a door
    /// is, so anything that implements IInteractable works.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerActionController))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float reach = 1.8f;
        [Tooltip("Height above the feet that reach is measured from.")]
        [SerializeField, Min(0f)] private float reachHeight = 1f;

        /// <summary>What pressing Interact would use right now, or null. The UI prompt reads this.</summary>
        public IInteractable Focus { get; private set; }

        private PlayerInputReader input;
        private PlayerActionController actions;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            actions = GetComponent<PlayerActionController>();
        }

        private void OnEnable()
        {
            input.InteractPressed += HandleInteractPressed;
        }

        private void OnDisable()
        {
            input.InteractPressed -= HandleInteractPressed;
            Focus = null;
        }

        private void Update()
        {
            // One lookup for both the prompt and the button, so they always agree.
            Vector3 origin = transform.position + Vector3.up * reachHeight;
            Focus = actions.IsBusy ? null : Interactables.FindNearest(origin, reach);
        }

        private void HandleInteractPressed()
        {
            Focus?.Interact(transform.position);
        }
    }
}

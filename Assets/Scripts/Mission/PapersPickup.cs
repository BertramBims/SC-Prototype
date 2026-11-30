using StillCursed.Interaction;
using UnityEngine;

namespace StillCursed.Mission
{
    /// <summary>
    /// The objective item. Uses the same IInteractable interface as doors, so the Interact button
    /// and the on-screen prompt work without any changes to the player.
    /// </summary>
    public sealed class PapersPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private LevelMission mission;
        [Tooltip("PLACEHOLDER wording shown next to the button.")]
        [SerializeField] private string prompt = "PLACEHOLDER Take";

        public Vector3 InteractionPoint => transform.position;
        public string Prompt => prompt;

        private void OnEnable()
        {
            Interactables.Register(this);
        }

        private void OnDisable()
        {
            Interactables.Unregister(this);
        }

        public void Interact(Vector3 userPosition)
        {
            mission.CollectPapers();
            // Switching the object off hides it and removes it from the interactables.
            gameObject.SetActive(false);
        }
    }
}

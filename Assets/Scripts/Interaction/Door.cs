using System;
using UnityEngine;

namespace StillCursed.Interaction
{
    /// <summary>
    /// A swinging door. It rotates its hinge, and the leaf's collider goes with it, so a closed door
    /// blocks sight, sound and bolts without any extra code. It swings away from whoever opens it.
    ///
    /// Setup: this object sits in the middle of the doorway (X along the wall); 'hinge' is a child at
    /// one edge with the door leaf under it, reaching along +X.
    /// </summary>
    public sealed class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform hinge;
        [SerializeField, Range(30f, 150f)] private float openAngle = 100f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(30f)] private float swingSpeed = 300f;
        [Tooltip("Height of the interaction point above the doorway floor.")]
        [SerializeField, Min(0f)] private float interactionHeight = 1f;

        [Header("Prompt text")]
        [SerializeField] private string openPrompt = "Open Door";
        [SerializeField] private string closePrompt = "Close Door";

        /// <summary>Raised with true when it starts opening, false when it starts closing.</summary>
        public event Action<bool> OpenChanged;

        public bool IsOpen { get; private set; }
        public Vector3 InteractionPoint => transform.position + Vector3.up * interactionHeight;
        public string Prompt => IsOpen ? closePrompt : openPrompt;

        private Quaternion closedRotation;
        private float currentAngle;
        private float targetAngle;

        private void Awake()
        {
            if (hinge == null)
            {
                Debug.LogError($"[{nameof(Door)}] '{name}' has no hinge assigned.", this);
                enabled = false;
                return;
            }

            closedRotation = hinge.localRotation;
        }

        private void OnEnable()
        {
            Interactables.Register(this);
        }

        private void OnDisable()
        {
            Interactables.Unregister(this);
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle))
            {
                return;
            }

            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, swingSpeed * Time.deltaTime);
            hinge.localRotation = closedRotation * Quaternion.Euler(0f, currentAngle, 0f);
        }

        public void Interact(Vector3 userPosition)
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open(userPosition);
            }
        }

        public void Open(Vector3 userPosition)
        {
            if (IsOpen)
            {
                return;
            }

            // A positive angle swings the leaf toward -Z, which is away from someone standing on +Z.
            bool isUserInFront = transform.InverseTransformPoint(userPosition).z > 0f;
            targetAngle = isUserInFront ? openAngle : -openAngle;

            IsOpen = true;
            OpenChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            targetAngle = 0f;
            IsOpen = false;
            OpenChanged?.Invoke(false);
        }
    }
}

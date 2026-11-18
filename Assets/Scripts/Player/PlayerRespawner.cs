using System;
using StillCursed.Cameras;
using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// Sends the player back to the last checkpoint when a guard catches them.
    /// Temporary: in the final game, being caught starts combat instead.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(StealthTarget))]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerRespawner : MonoBehaviour
    {
        [Tooltip("Where to respawn. Leave empty to use where the player started.")]
        [SerializeField] private Transform checkpoint;
        [Tooltip("So the camera jumps with the player instead of flying across the level.")]
        [SerializeField] private CameraRigController cameraRig;

        public event Action Respawned;

        private CharacterController controller;
        private StealthTarget stealthTarget;
        private PlayerMovement movement;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            stealthTarget = GetComponent<StealthTarget>();
            movement = GetComponent<PlayerMovement>();
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        private void OnEnable()
        {
            stealthTarget.Caught += Respawn;
        }

        private void OnDisable()
        {
            stealthTarget.Caught -= Respawn;
        }

        public void SetCheckpoint(Transform newCheckpoint)
        {
            checkpoint = newCheckpoint;
        }

        public void Respawn()
        {
            Vector3 position = checkpoint != null ? checkpoint.position : startPosition;
            Quaternion rotation = checkpoint != null ? checkpoint.rotation : startRotation;

            // A CharacterController overwrites position changes while it's enabled, so switch it off to teleport.
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;

            movement.ResetMotion();

            if (cameraRig != null)
            {
                cameraRig.SnapToTarget();
            }

            Respawned?.Invoke();
        }
    }
}
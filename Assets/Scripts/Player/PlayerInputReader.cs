using System;
using StillCursed.Controls;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StillCursed.Player
{
    /// <summary>
    /// The only player script that knows the Input System exists.
    /// It translates raw input into plain values and C# events that gameplay scripts read.
    /// Swap this out (AI, cutscene, replay) and the gameplay scripts never notice.
    /// </summary>

    public sealed class PlayerInputReader : MonoBehaviour
    {
        //One-shot button presses. Gameplay scripts subscribe to these.
        public event Action CrouchPressed;
        public event Action DashVaultPressed;
        public event Action InteractPressed;
        public event Action AttackPressed;
        public event Action<bool> AimChanged;
        public event Action TopDownToggled;
        public event Action PausePressed;

        /// <summary>+1 = zoom in (closer), -1 = zoom out.</summary>
        public event Action<int> ZoomStepped;
        public event Action ZoomCycled;

        /// <summary>Raised with -1 (rotate left) or +1 (rotate right).</summary>
        public event Action<int> CameraRotatePressed;

        // Continuous values. Gameplay scripts poll these every frame.
        public Vector2 MoveInput { get; private set; }
        public Vector2 AimDirectionInput { get; private set; }
        public bool IsAimHeld { get; private set; }

        /// <summary>True if the most recent input came from a gamepad. For button prompts.</summary>
        public bool IsUsingGamepad { get; private set; }

        public Vector2 PointerScreenPosition => controls.Player.PointerPosition.ReadValue<Vector2>();

        private PlayerControls controls;
        private Gamepad rumblingPad;
        private float rumbleEndTime;

        private void Awake()
        {
            controls = new PlayerControls();

            // Assume the gamepad if one is plugged in, until the first input says otherwise.
            IsUsingGamepad = Gamepad.current != null;
        }

        private void OnEnable()
        {
            PlayerControls.PlayerActions player = controls.Player;

            // Value actions: 'performed' fires when the value changes, 'canceled' when it returns to zero.
            player.Move.performed += HandleMove;
            player.Move.canceled += HandleMove;
            player.AimDirection.performed += HandleAimDirection;
            player.AimDirection.canceled += HandleAimDirection;


            // Held buttons: 'performed' on press, 'canceled' on release.
            player.Aim.performed += HandleAim;
            player.Aim.canceled += HandleAim;

            // Tap buttons: only care about the press.
            player.Crouch.performed += HandleCrouch;
            player.DashVault.performed += HandleDashVault;
            player.Interact.performed += HandleInteract;
            player.Attack.performed += HandleAttack;

            controls.Camera.Zoom.performed += HandleZoom;
            controls.Camera.CycleZoom.performed += HandleCycleZoom;

            controls.Camera.ToggleTopDown.performed += HandleToggleTopDown;
            controls.Camera.RotateCamera.performed += HandleCameraRotate;

            controls.Menu.Pause.performed += HandlePause;

            controls.Player.Get().actionTriggered += HandleAnyAction;
            controls.Camera.Get().actionTriggered += HandleAnyAction;
            controls.Menu.Get().actionTriggered += HandleAnyAction;

            controls.Enable();
        }

        private void OnDisable()
        {
            PlayerControls.PlayerActions player = controls.Player;

            player.Move.performed -= HandleMove;
            player.Move.canceled -= HandleMove;
            player.AimDirection.performed -= HandleAimDirection;
            player.AimDirection.canceled -= HandleAimDirection;
            player.Aim.performed -= HandleAim;
            player.Aim.canceled -= HandleAim;
            player.Crouch.performed -= HandleCrouch;
            player.DashVault.performed -= HandleDashVault;
            player.Interact.performed -= HandleInteract;
            player.Attack.performed -= HandleAttack;

            controls.Camera.Zoom.performed -= HandleZoom;
            controls.Camera.CycleZoom.performed -= HandleCycleZoom;

            controls.Camera.ToggleTopDown.performed -= HandleToggleTopDown;
            controls.Camera.RotateCamera.performed -= HandleCameraRotate;

            controls.Menu.Pause.performed -= HandlePause;

            controls.Player.Get().actionTriggered -= HandleAnyAction;
            controls.Camera.Get().actionTriggered -= HandleAnyAction;
            controls.Menu.Get().actionTriggered -= HandleAnyAction;

            controls.Disable();
            StopRumble();

            // Clear held state so nothing says "stuck" if the object is disabled mid-press.
            MoveInput = Vector2.zero;
            AimDirectionInput = Vector2.zero;
            IsAimHeld = false;
        }

        private void OnDestroy()
        {
            // The generated class owns native resources; release them.
            controls.Dispose();
        }

        /// <summary>Turn gameplay input on or off (cutscenes, menu, death) without touching the camera map.</summary>
        public void SetGameplayInputEnabled(bool isEnabled)
        {
            if (isEnabled)
            {
                controls.Player.Enable();
                return;
            }

            controls.Player.Disable();
            MoveInput = Vector2.zero;
            AimDirectionInput = Vector2.zero;
            IsAimHeld = false;
        }

        /// <summary>Turn off movement and camera input while a menu is open. Pause stays on.</summary>
        public void SetPaused(bool isPaused)
        {
            if (isPaused)
            {
                SetGameplayInputEnabled(false);
                controls.Camera.Disable();
                StopRumble();
                return;
            }

            controls.Camera.Enable();
            SetGameplayInputEnabled(true);
        }

        private void HandlePause(InputAction.CallbackContext context)
        {
            PausePressed?.Invoke();
        }

        /// <summary>Shake the gamepad, if that's what the player is using. Strengths are 0 to 1.</summary>
        public void Rumble(float lowFrequency, float highFrequency, float seconds)
        {
            if (!IsUsingGamepad || Gamepad.current == null)
            {
                return;
            }

            rumblingPad = Gamepad.current;
            rumblingPad.SetMotorSpeeds(lowFrequency, highFrequency);
            // Unscaled: hit-stop and end screens mustn't leave the motors running.
            rumbleEndTime = Time.unscaledTime + seconds;
        }

        private void Update()
        {
            if (rumblingPad != null && Time.unscaledTime >= rumbleEndTime)
            {
                StopRumble();
            }
        }

        private void StopRumble()
        {
            if (rumblingPad == null)
            {
                return;
            }

            rumblingPad.SetMotorSpeeds(0f, 0f);
            rumblingPad = null;
        }

        /// <summary>Leaves only Interact on, for "press to continue" screens.</summary>
        public void SetConfirmOnlyInput()
        {
            SetGameplayInputEnabled(false);
            controls.Player.Interact.Enable();
        }

        private void HandleAnyAction(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                IsUsingGamepad = context.control.device is Gamepad;
            }
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            MoveInput = context.ReadValue<Vector2>();
        }

        private void HandleAimDirection(InputAction.CallbackContext context)
        {
            AimDirectionInput = context.ReadValue<Vector2>();
        }

        private void HandleAim(InputAction.CallbackContext context)
        {
            IsAimHeld = context.performed;
            AimChanged?.Invoke(IsAimHeld);
        }

        private void HandleCrouch(InputAction.CallbackContext context)
        {
            CrouchPressed?.Invoke();
        }

        private void HandleDashVault(InputAction.CallbackContext context)
        {
            DashVaultPressed?.Invoke();
        }

        private void HandleInteract(InputAction.CallbackContext context)
        {
            InteractPressed?.Invoke();
        }

        private void HandleAttack(InputAction.CallbackContext context)
        {
            AttackPressed?.Invoke();
        }

        private void HandleZoom(InputAction.CallbackContext context)
        {
            float value = context.ReadValue<float>();
            if (Mathf.Approximately(value, 0f))
            {
                return;
            }

            ZoomStepped?.Invoke(value > 0f ? 1 : -1);
        }

        private void HandleCycleZoom(InputAction.CallbackContext context)
        {
            ZoomCycled?.Invoke();
        }

        private void HandleToggleTopDown(InputAction.CallbackContext context)
        {
            TopDownToggled?.Invoke();
        }

        private void HandleCameraRotate(InputAction.CallbackContext context)
        {
            float value = context.ReadValue<float>();
            if (Mathf.Approximately(value, 0f))
            {
                return;
            }

            CameraRotatePressed?.Invoke(value > 0f ? 1 : -1);
        }
    }
}

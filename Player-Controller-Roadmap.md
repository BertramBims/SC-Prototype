# Player Controller — Roadmap

Custom 3D player replacing Unity Starter Assets' Third Person Controller. Built in small, testable slices.
Workflow: Claude writes each script and explains the choices; Bertram types it himself in Visual Studio and asks questions.

## Architecture
- `PlayerInputReader` — the only script that touches the Input System. Exposes values + C# events.
- One MonoBehaviour per feature (`PlayerMovement`, `PlayerCrouch`, `PlayerDash`, `PlayerVault`, `PlayerInteractor`, `PlayerMelee`, `PlayerRanged`), reading from the input reader.
- `CharacterController` (kinematic) instead of Rigidbody: precise control for stealth, vaulting, dashing.
- Movement is relative to the camera rig's **yaw** (the `CameraRig` root), not the camera itself (top-down safe).
- Every movement state exposes a noise radius for enemy hearing.
- **Two state layers:** locomotion (`PlayerMovementState`: Idle / Walking / CrouchIdle / CrouchWalking) in `PlayerMovement`, and exclusive actions (`PlayerAction`: None / Dashing / later Vaulting, Interacting, Attacking, Takedown) in `PlayerActionController` (`TryBegin` / `End`).
- `PlayerMovement` is the only script that calls `controller.Move`. Others (dash) steer through `SetVelocityOverride` / `ClearVelocityOverride`. `ResetMotion()` after teleports.
- Crouch owns body shape (capsule height, ceiling check); movement owns speed/noise and reads `PlayerCrouch.IsCrouching`. Crouch is blocked while an action runs.
- Velocity readback after `controller.Move` only when `CollisionFlags.Sides` is set (fixed 2026-11-16: reading back every frame let the floor swallow small first-frame steps at high FPS, causing random input delay).

## Dash (`PlayerDash`)
- Fixed distance (3.5 m) over 0.18 s, shaped by an AnimationCurve (fast start, eased end); exact per-frame velocity = distance / dt, so it's frame-rate independent.
- Input direction, or facing with no input; snaps rotation to the dash.
- 0.4 s cooldown after it ends, 0.12 s input buffer, ground-only by default.
- `DashStarted` event + `NoiseRadius` (7 m) → `PlayerNoiseEmitter` emits a dash noise.
- `[DefaultExecutionOrder(-10)]` so it sets the override before movement runs.

## Stealth: concealment (`StillCursed.Stealth`)
- `HidingZone` — trigger volume on bushes / tall grass / curtains. Options: requires crouch, hides while moving.
- `PlayerConcealment` — tracks zones the player is inside, exposes `IsHidden` + `HiddenChanged`.
- `StealthTarget` — what guards read (head/chest points, IsHidden, posture, `Caught`).
- Three kinds of hiding, built at different times:
  1. Passive zones (bushes, grass) — ✅ with crouch.
  2. Darkness / light level — later, turns `IsHidden` into a visibility value.
  3. Active hiding spots (closets, under beds) — with Interaction: press F, locked in, enemies may search if they saw you enter.

## Camera rig (`StillCursed.Cameras.CameraRigController`)
- Hierarchy: CameraRig (position + yaw) → PitchPivot (pitch) → Camera (orthographic, local z = -distance).
- Replaces bababuyyy's `IsometricCameraController` but keeps its pixel snap: snap focus to texel grid in camera space, pass sub-texel error to the upscale shader via `_PixelPanOffset`.
- 45° yaw steps (start 45°), default pitch 30°, top-down toggle to 90°, 3 zoom presets (ortho size 4 / 5.5 / 7.5).
- Uses unscaled time so it stays responsive during Ether slow-mo. `SnapToTarget()` for respawns.

## Controls (PlayerControls.inputactions — maps: Player, Camera)
| Action | KB&M | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Crouch (toggle) | C | B / Circle |
| DashVault (contextual) | Left Shift | A / Cross |
| Interact | F | X / Square |
| Attack | LMB | RB / R1 |
| Aim (hold) | RMB | — |
| AimDirection | — | Right stick (aims whenever pushed) |
| PointerPosition | Mouse position | — |
| RotateCamera 45° | Q / E | D-pad left / right |
| ToggleTopDown | R | D-pad up |
| Zoom (step between presets) | Scroll wheel | — |
| CycleZoom | — | D-pad down |

Decisions:
- No sprint for now: one fast walk + crouch. Revisit after playtesting.
- Camera tilt is a toggle between default angle and bird's-eye, not free tilt.
- Zoom is 3 presets, not free zoom, to keep pixel density consistent.
- Standing up under something low is refused (raises `StandUpBlocked`), not queued.
- Animation postponed until a placeholder character + animations are found (Bertram doesn't model/animate himself).

## Slices
1. ✅ Input asset + input reader + movement (2026-11-16)
2. ✅ Camera rig (2026-11-16)
3. ✅ Crouch + hiding zones (2026-11-16)
4. ✅ Dash + player action state machine (2026-11-17)
5. ✅ First enemy — full guard AI with patrol, vision, hearing, search, shouting (2026-11-19). Details in **Guard-AI-Plan.md**.
6. Vault / mantle (contextual DashVault: vault if a vaultable obstacle is ahead, else dash)
7. Interaction (`IInteractable`: doors, lights, active hiding spots, later alarm bells)
8. Noise system extras (surface multipliers, bush rustle, player noise rings) — core noise events already built with the guard
9. Building interiors (roof / upper-floor hiding when inside; also player-in-bush visibility)
10. Melee
11. Ranged (mouse: cursor; gamepad: right stick)
- Animation: whenever a placeholder model is ready

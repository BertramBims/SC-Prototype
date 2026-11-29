# Work Log

Demo day: Monday 2026-11-30, 10:00.

---

## 2026-11-29, 23:45: Project check (no changes)

- Unity bridge works. `PrototypeEnvironmentScene` open, Console free of errors.
- Found five problems: sight points under the floor, wrong build scene, guard search speed,
  guard "stuck" arrival never used, guard eyes about 1 m too high.
- Bertram committed the handoff and plan docs.

---

## 2026-11-29, 23:50: CLAUDE.md brought up to date

**Why:** it still described a 2D game with Shift to run.

- Now says: 3D, angled top-down orthographic camera, pixel art rendering, URP.
- Keyboard + mouse **and** gamepad; controls listed for both. Left Shift dashes, no sprint.
- Added the player architecture rules (input reader, one `controller.Move`, action controller).
- Removed the 2D-only note "head and body sprites are separate". Weapons are "separate objects".

---

## 2026-11-29, 23:52: Bug fixes

| File | Change | Why |
|---|---|---|
| `Player/StealthTarget.cs` | `height + 0.5f` became `height * 0.5f` | Head and chest points sat near or below the floor, so guards could barely see you, least of all crouched |
| `Player/StealthTarget.cs`, `Player/PlayerMovement.cs` | `&` became `&&` | `&` evaluates both sides, so a missing component would crash |
| `Enemies/GuardBrain.cs` | Search uses `SearchSpeed`, not `SearchRadius` | Guards searched at 6 m/s instead of 3 |
| `Enemies/GuardBrain.cs` | Patrol wait uses the randomised `waitTime` | The variation was calculated, then ignored |
| `Enemies/GuardMotor.cs` | `HasArrived` returns the stuck timer result | The "close but blocked" rule never triggered |
| `Stealth/NoiseDebugView.cs` | Uses `GetColor` | Alarm noises were drawn in the footstep colour |

**Scene and project (through the Unity editor API)**

- `Guard`, `Guard (1)`, `Guard (2)`: pivot moved to the **feet**. The capsule mesh moved to a new
  child `Visual` (with `Nose` under it), collider centre y = 1, agent Base Offset = 0,
  `DetectionIndicator` raised by 1 to stay in the same place.
  Eyes are now at 1.6 m as the profile says (before: about 2.65 m).
- Build Settings: `PrototypeEnvironmentScene` is the build scene. `ShaderTest` is listed but off.

**Expect different difficulty:** guards now see you properly, walls and hedges block their sight and
hearing more (eyes are lower), and "caught" now measures flat distance (1 m).

**Test**
1. Crouch in plain view of a guard: the meter should fill (slower than standing).
2. Crouch behind a low hedge or fence: check whether it now hides you as you want.
3. Let a guard catch you: respawn should still work.
4. Get seen, then break line of sight: the guard should search at a jog, not a sprint.

---

## 2026-11-29, 23:55: Ranged attack

**Controls**

| | Aim | Fire |
|---|---|---|
| Mouse | Hold RMB, point with cursor | LMB |
| Gamepad | Push right stick | Right Shoulder |

Button West was not used for firing: your right thumb is on the stick while aiming, and West is
already Interact. No change to the input asset was needed.

**New scripts**

| Script | Job |
|---|---|
| `Player/PlayerRanged.cs` | Reads aim and fire, picks the direction, reload, pools bolts |
| `Player/AimLineView.cs` | PLACEHOLDER aim line; dims while reloading |
| `Combat/Bolt.cs` | Flies flat, sphere cast per frame; hit or miss |
| `Combat/IHittable.cs` | "Something a projectile can hit" |
| `Enemies/GuardKnockout.cs` | One hit downs a guard and tips them over |

**Changed:** `PlayerAction` (+ Shooting), `PlayerMovement` (facing override so you can strafe while
aiming), `NoiseKind` (+ Distraction), `GuardHearing`, `GuardProfile` (+ Distraction Suspicion 0.65).

**Scene / assets**
- `Player`: added `PlayerRanged` and `AimLineView`; new child `PLACEHOLDER_AimLine`.
- Guards: added `GuardKnockout`.
- `Assets/Prefabs/PLACEHOLDER_Bolt.prefab`, `Assets/Materials/PLACEHOLDER_Bolt.mat`,
  `Assets/Materials/PLACEHOLDER_AimLine.mat`.

**Tuning knobs**
- Reload time, shot recovery, stick threshold: `Player > PlayerRanged`.
- Speed, range, hit radius (aim forgiveness), miss noise radius: the bolt prefab.
- How strongly guards react to a miss: `TEST_Guard` profile.

**Checked in Play mode (scripted by Claude)**
- Standing sight points: head 1.68, chest 1.02. Crouched: head 0.98, chest 0.63.
- Simulated gamepad: right stick aimed, Right Shoulder fired, `Guard (2)` went down.
- A miss noise 4 m behind `Guard (1)`: Suspicious, walked to the spot, went back to post.

**Still to test by hand**
- Mouse: RMB aim + LMB, cursor on a guard, cursor on the ground, top-down view (R).
- Your real gamepad: is stick aiming precise enough at long range?
- Dash while aiming; shooting into a wall right next to you.
- A build.

**Not in this version:** aim zoom, stronger charged shot, guards noticing bodies, respawn does not
revive downed guards.

**Placeholders to replace before release:** bolt box and material, aim line and material, guard
tip-over fall, the existing "?" / "!" indicator.

---

## 2026-11-30, 00:10: D-pad camera rotation

**Why:** D-pad right turned the camera left.

- `PlayerControls.inputactions`: swapped D-pad left and right on `RotateCamera`.
  `PlayerControls.cs` regenerated itself. Keyboard Q / E unchanged.

**Test:** press D-pad right and left in Play mode.

---

## 2026-11-30, 00:10 to 00:20: Character models and animation

**Who wears what** (Polytope Studio models, Quaternius animations)

| | Model | Held item |
|---|---|---|
| Player | `Model_RedHood_Male`, cape off | Polytope bow turned sideways: `PLACEHOLDER_Crossbow` |
| Guards | `Model_Knight_Male` | Sword |

The male default follows the Ideas doc, which calls the Cursed One "him".
The player's cape is off because it stuck straight out while crouching.

### Swapping a model
1. Open `Assets/Prefabs/Characters/PlayerVisual.prefab` (or `GuardVisual.prefab`).
2. Delete the model child.
3. Drag in another from `Assets/Prefabs/Characters/Models`. Leave position at 0, 0, 0.
4. Save. All guards update together.

Ready to use: `RedHood`, `Cloth` and `Knight`, each Male and Female, plus the old capsules
(`Model_Capsule_Player`, `Model_Capsule_Guard`). The held item belongs to the model
(RedHood and Cloth carry the bow, Knight the sword).

**Using a new humanoid model:** import it with Rig = Humanoid, make a prefab with its Animator on
the root, and drop it into the visual prefab. No controller setup: the animator scripts assign it.

**Changing outfit parts:** open a model prefab and switch part objects on or off.

### What was built
| Item | Job |
|---|---|
| `Animations/Player.controller` | Idle / walk / run, crouch idle / walk, dash roll, upper-body aim and shoot layer |
| `Animations/Guard.controller` | Idle / walk / run, death |
| `Animations/UpperBody.mask` | Lets the arms aim while the legs keep walking |
| `Player/PlayerAnimator.cs` | Sends player state to the Animator |
| `Enemies/GuardAnimator.cs` | Sends guard speed and knockout to the Animator |
| `Enemies/GuardKnockout.cs` | Animated guards face the shot and play death; capsules still tip over |

**Import / scene changes**
- `UAL1_Standard.fbx`: root motion baked into pose for the ten clips used (root motion stays off).
- `Player` and all guards: old `Visual` replaced by the visual prefab; animator scripts added.
- Unity updated `PT_Armors_Material.mat` (Polytope) by itself when the models were first used.

**Checked in Play mode (scripted, with photos of the poses):** player idle, run, aim, crouch idle,
crouch walk and dash; guard idle, walk and death. No exceptions.

**Still to check by eye**
- Foot sliding. Tune `Run Clip Speed` / `Crouch Clip Speed` on the animator scripts.
- Sideways and backward walking while aiming: the free library has forward clips only, so strafing
  slides. Backpedalling plays the legs in reverse.
- Dash roll length (0.45 s, on the `Dash` state in `Player.controller`).
- Swapping to a capsule model (built, not tried).

**Noticed, not changed:** at the starting camera angle the windmill hides the player at spawn.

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

---

## 2026-11-30, 00:25 to 00:40: Backpedal, aim assist, toon materials, player colours

### Walking backwards
The legs did play in reverse, but a fast jog in reverse looks like running forward.
- `PlayerMovement`: new `IsBackpedalling`. While aiming and walking away from the aim, speed is
  multiplied by **0.55** (`Backpedal Speed Multiplier`; set 1 to remove the slowdown).
- `Player.controller`: new `Backpedal` state, the walk clip played in reverse.
- `PlayerAnimator`: sends the flag and the negative playback rate.

### Gamepad aim assist (`PlayerRanged`)
Stick aim bends toward the visible guard closest to the stick direction.
- `Assist Angle` 12 degrees (0 = off), `Assist Strength` 0.7 (1 = snap).
- Ignores guards behind walls and downed guards. Mouse aim is unchanged.

### Toon materials
- New shader `Shaders/ToonLighting/ToonLitMasked.shader`: our toon lighting, with Polytope's colour
  masks so every region keeps its own swatch.
- `MAT_ToonCharacter_Player` (browns and greys), `MAT_ToonCharacter_Guard` (original colours),
  `MAT_ToonCharacter_GanzSe`.
- Bow uses `MAT_ToonBrown`; sword and bolt use `MAT_ToonGrey`; capsules grey / red.

**Changing the player's colours:** select `Assets/Materials/Toon/MAT_ToonCharacter_Player` and edit
the Cloth, Leather and Metal swatches. Changes show immediately. Guards use their own material.

### Models
- `Model_RedHood_*` renamed to `Model_Hooded_*` (references kept).
- New alternative: `Model_GanzSe_BrownLeather`. Swap it into `PlayerVisual` like any other.
- The hooded cape is still switched off; switch on the `..._cape` part in the model prefab to see it.

**Undo the new look:** commit `eb60e6d` has the red version with Polytope's own materials.

### Checked
- Shader compiles; materials viewed in preview renders and the in-game pixel view (edit mode).
- Backwards playback of the legs measured in Play mode (before the new state was added).

**Not tested:** the new backpedal state and slowdown, and aim assist. Play mode kept stopping
during the scripted test, so these need a hands-on check:
1. Aim with the right stick, walk away from the aim: slower, with a backward walk.
2. Aim a little beside a guard: the line should lean onto the guard. Far beside: no pull.
3. Aim near a guard behind a wall: no pull.

Unity rewrote `PT_Weapons_Material.mat` by itself. `Assets/Free Pack` (audio, not added by Claude)
is about 308 MB and untracked.

---

## 2026-11-30, 00:45 to 00:55: Dash length and sound

### Dash
**Why:** the move finished in 0.18 s while the roll animation ran on for 0.45 s.
- Dash is now **4.5 m over 0.5 s** (was 3.5 m over 0.18 s), easing into roughly running speed.
- The roll animation is fitted to the dash length (`DashRate` in `Player.controller`,
  `Roll Clip Seconds` on `PlayerAnimator`).
- Tune `Dash Distance` and `Dash Duration` on `PlayerDash`; the animation follows.

### Sound
| Script (`Scripts/Audio`) | Job |
|---|---|
| `SoundCue` | A sound as data: clips, volume, pitch range, distance |
| `PlayerAudio` | Footsteps (quieter crouched), dash, shot, caught |
| `GuardAudio` | Chainmail loop by walking speed, alert, hit, body fall |
| `NoiseAudio` | Bolt impact where a miss lands |
| `CombatMusic` | "Pursuit of the Death" while a guard is Alert, 6 s hold, 3 s fade |

**Swap or tune a sound:** edit the assets in `Assets/Audio/Cues`. Ambience and music are on the
children of the `Audio` object in the scene.

**Scene:** `AudioListener` moved to `Camera Rig` (the camera's own one is disabled), so distance
is measured from the player's position. New `Audio` object: `Music`, `NoiseAudio`, `Ambience_Night`,
`Ambience_Wind`, `Ambience_Fountain`.

**Import settings changed:** music and ambience stream from disk; the chainmail loop is mono.

**Audio files in use** (about 30 MB; the footsteps stay in Starter Assets). At 00:56 they were moved
from the imported packs into `Assets/Audio/Clips` through Unity, so references held. Original packs,
for credits:

| Now in | From pack | Files |
|---|---|---|
| `Clips/SFX` | `Free Pack` | Magic Spell_Simple Swoosh_6, Magic Spell_Short Reverse_1, Metal impact 5, Metal Impact 7, Bloody punch, Heavy Object Impact 4, Heavy Object Impact 10, Walking in ChainMail - Loop |
| `Clips/Ambience` | `Nature - Essentials` | Ambiance_Night, Ambiance_Wind_Forest, Ambiance_Stream_Calm |
| `Clips/Music` | `Skaia.Pursuit of the Death` | Pursuit of the Death |

Left over and referenced by nothing: `Assets/Free Pack` (43 files), `Assets/Nature - Essentials`
(15 files) and the empty `Assets/Skaia.Pursuit of the Death` folder. Nothing was deleted.

**Stand-ins:** there is no bow sound, so the shot is a pitched-up swoosh. No guard voice, and
nothing plays on Suspicious.

**Not tested in Play mode** (the bridge kept dropping out of Play mode): compiles, wiring checked,
no Console errors. By ear and eye:
1. Dash while standing, running and crouched: roll finishes with the movement.
2. Footsteps, shot, missed-bolt clatter, guard hit and fall.
3. Walk near a guard (chainmail) and the fountain (water).
4. Get spotted: music comes in; hide or get caught: it fades.

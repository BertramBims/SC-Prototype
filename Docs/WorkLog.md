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

---

## 2026-11-30, 01:00 to 01:05: Music level and Modular Village

- `Audio/Music` > `CombatMusic` volume 0.55 → **0.33** (60%). Other sound levels untouched.

**Why no textures showed:** `Assets/Modular Village` has none. It is 155 `.obj` models and one
`.mtl` file of flat colours. Unity's import showed those colours much paler than the file's values.

**Done**
- 22 toon materials in `Assets/Materials/Toon/Village` (`Custom/ToonLit`), one per colour, using
  the file's values.
- All 155 models remapped to them in their import settings (389 slots), so every instance is toon.
- Checked with before / after preview renders.

**Change a colour:** edit the `MAT_Village_...` material (`Base Color`, and set `Color 2` and
`Color 3` to the same value, or the shader paints patches).

**Before building with these**
- They are small: a wall is 1 m high and a door 1.35 m, while characters are about 1.8 m.
  A Scale Factor around 2 in import settings looks right.
- They have no colliders. Walls need them to block guard sight and the NavMesh.

---

## 2026-11-30, 01:10: Village scale and colliders

All 155 models: **Scale Factor 2** and **Generate Colliders** (mesh colliders, so doorways and
arches can be walked through). No scene objects changed.

Sizes now: wall 2 x 2 m, floor tile 2 x 2 m, tall doorway 4 m high, simple door 2.7 m high.

**Found while checking for the interior view:** the existing houses cannot be entered. Each
`wall-door` piece has a box collider across the whole wall section, and the door has its own.
They also have no inner walls or stairs.

---

## 2026-11-30, 01:13 to 01:18: Interior view and doors

### What it does
Inside a building the roof stops drawing and the camera goes top-down. Your room is normal, rooms
you've been in are dim and grey, the rest are dark, and guards in other rooms are not drawn.
Doors open and close with Interact (F / West). Guards open doors they walk into and leave them open.
Ground floor only.

| Script | Job |
|---|---|
| `Interiors/Building` | Footprint trigger, its rooms, what to hide when you're inside |
| `Interiors/Room` | One room's trigger box and "discovered" flag |
| `Interiors/InteriorView` | Finds your room, fades room looks, hides occupants, tells the camera |
| `Interiors/RoomOccupant` | On guards: stops drawing them in unseen rooms |
| `Interaction/IInteractable`, `Interactables`, `Door` | Shared interaction and the swinging door |
| `Player/PlayerInteractor` | Uses the nearest interactable within 1.8 m |
| `Enemies/GuardDoorUser` | Guards open doors |
| `Shaders/ToonLighting/RoomVisibility.hlsl` | Darkens and greys pixels inside unseen room boxes |

`ToonLit`, `ToonLitTextured`, `ToonLitMasked` and `ToonLitNoOutline` call that include.
`CameraRigController` gained `SetInteriorView` (file encoding kept).

### Scene
- `TestHouse` at (-10, 0, -4), three rooms, prefab `Prefabs/Buildings/PLACEHOLDER_TestHouse`.
- `Prefabs/Buildings/Door` is reusable.
- New object `Interiors` (InteriorView). `PlayerInteractor` on Player; `GuardDoorUser` and
  `RoomOccupant` on guards.
- NavMesh rebaked into `NavMesh-Interiors.asset`.

### Making another building
1. Parent object with a trigger `BoxCollider` over the footprint, plus `Building`
   (layer Ignore Raycast).
2. One child per room: trigger box just **inside** the walls, plus `Room` (same layer).
3. Drag roof objects into `Hidden When Inside`.
4. Place `Door` prefabs in 1.4 m gaps (X along the wall).
5. Rebake the NavMesh.
Walls must use the toon shaders listed above to behave. Maximum 32 rooms.

**Tuning:** room brightness, saturation and fade time on `Interiors`.

**Checked:** compiles, no shader errors, preview render of the three room looks, NavMesh paths in
and between rooms, closed doors block sight lines.

**Not tested in Play mode** (it kept dropping): opening doors, entering and leaving, camera switch,
guards hiding and opening doors.

**Known limits:** aim assist and mouse snap can still lock onto a guard you can't see through an
open door; doors make no noise; no on-screen prompt.

---

## 2026-11-30, 01:22 to 01:27: Door prompt

Near a door a prompt appears above it: a blue **X** on gamepad, **F** on keyboard, following
whichever you used last.

- New `UI/InteractPrompt.cs`; prefab `Prefabs/UI/PLACEHOLDER_InteractPrompt`, placed in the scene.
- `IInteractable` gained `Prompt`; `Door` has `Open Prompt` and `Close Prompt` text fields.
- `PlayerInteractor.Focus` drives both the prompt and the button.
- `PlayerInputReader.IsUsingGamepad` tracks the device.

Bertram confirmed the interior view and doors work in play.

**Replace before release (AI Policy):** the prompt box and button circle (Unity's built-in
shapes). Prompt text: "Open Door" is Bertram's wording; "Close Door" was added by Claude to match
and needs Bertram's approval or rewrite.

**Test:** walk up to a door with gamepad, then touch the mouse or a key: the button should swap.

---

## 2026-11-30, 01:30 to 01:42: Level plan and mock-up

- `Docs/LevelPlan.md`: plan, decisions, layout and guard list.
- New scene `Assets/Scenes/Level_Compound.unity`, copied from the prototype scene with the town
  removed. The prototype scene is unchanged.
- Under `Level`: outer wall, courtyard walls, Storage (4 rooms), Barracks (3), Office (4),
  15 doors, cover, 22 hiding bushes, 6 guards, 4 patrol routes, markers.
- New prefabs `Prefabs/Guard` and `Prefabs/BushHidingSpot`.
- NavMesh: `Scenes/Level_Compound/NavMesh-Level-2.asset`.
- Grass manager is switched off in this scene (it would grow through floors).
- Added to Build Settings, **after** the prototype scene: a build still starts in the prototype.

**Not functional yet:** The Papers and exit zone are markers; getting caught still respawns at the
start.

**Checked:** all 14 key places reachable from the start, patrol legs connected, map render.
**Not play-tested.**

**To adjust:** move guards or `Point` objects under `PatrolRoutes` freely. After moving walls,
rebake the `NavMesh` object.

**Stand-ins:** there is no bow sound, so the shot is a pitched-up swoosh. No guard voice, and
nothing plays on Suspicious.

**Not tested in Play mode** (the bridge kept dropping out of Play mode): compiles, wiring checked,
no Console errors. By ear and eye:
1. Dash while standing, running and crouched: roll finishes with the movement.
2. Footsteps, shot, missed-bolt clatter, guard hit and fall.
3. Walk near a guard (chainmail) and the fountain (water).
4. Get spotted: music comes in; hide or get caught: it fades.

## 2026-11-30, 01:45: Playtest 1 of the mock-up (no code changes)

- Bertram played `Level_Compound`: patrols fair, corridors good, game too easy.
- Cause of "nobody reacted": `GuardKnockout` emits no noise event (the hit and fall are audio
  only), and guard vision only looks for the player, so bodies are never noticed.
- Cause of "can't see guards": `InteriorView` stops drawing guards in rooms you are not in.
- Added the feedback and a proposed order (A to D) to `Docs/LevelPlan.md`. Waiting for approval.
- Git at 01:45: 194 uncommitted entries, last commit `3a051e1 Sound`.

## 2026-11-30, 01:50 to 01:58: Level rules (step A)

**New scripts**
- `Mission/LevelMission`: the rules. Papers taken, spotted, caught, escaped, restart.
- `Mission/PapersPickup`: an `IInteractable`, so the door button and prompt work on it.
- `Mission/ExitZone`: trigger box; finishes the level if you carry the papers.
- `UI/ObjectiveHud` and `UI/LevelEndScreen`: only listen to the mission and show text.

**Changed**
- `PlayerInputReader`: new `SetConfirmOnlyInput()` for the win screen.
- `PlayerAudio`: the caught sound now follows `StealthTarget.Caught`, so it no longer needs
  `PlayerRespawner`.
- `GuardAudio`: chainmail fades out while time is frozen.

**Scene `Level_Compound`**
- New objects: `Mission`, `Level/Markers/ExitZone`, `PLACEHOLDER_ObjectiveHud`,
  `PLACEHOLDER_LevelEndScreen`. `PapersPickup` added to `PLACEHOLDER_ThePapers`.
- Removed `PlayerRespawner` from the Player (this scene only; the prototype still respawns).

**Why:** the mission knows the rules and raises events; the screens only react. Changing the wording
or the look never touches the rules.

**Tested in Play mode by script (player teleported):** seen by a sentry marks you spotted and shows
the caught screen; the level restarts clean; papers pick up and the objective changes; reaching the
exit shows the escape screen; F restarts. No Console errors.
**Not tested:** walking it by hand, the gamepad X on the win screen, how the screens look.

**To test:** play `Level_Compound`. Let a guard catch you. Then take the pink box in the north-east
office room, walk out through the main gate, and press X or F.

## 2026-11-30, 02:02 to 02:12: Awareness (step B)

**New**
- `Awareness/SilhouetteSense` (on the Player) and `Awareness/SilhouetteBody` (plain class, one per
  guard): a guard within 6 m who is in an unseen room, or outdoors behind scenery, is drawn as a
  silhouette. Downed guards never are.
- `Shaders/Awareness/GuardSilhouette` and `Materials/MAT_GuardSilhouette`: flat orange, drawn
  through walls and roofs. Change the colour on the material.
- `UI/ThreatMarkers` and `UI/TriangleGraphic` (PLACEHOLDER arrow): arrows around the player toward
  **moving** guards within 15 m, bigger and brighter when closer.

**Changed**
- `InteriorView`: new `IsIndoors` property.
- `MAT_ToonCharacter_Player`: render queue 2460, so silhouettes (2450) never paint over the player.
  A new player material needs the same queue.
- Scene `Level_Compound`: component on Player, new object `PLACEHOLDER_ThreatMarkers`.

**Why:** `InteriorView` still decides what is hidden. The sense only overrides how a guard is drawn,
by swapping materials, and runs after it (`DefaultExecutionOrder`).

**Tested in Play mode by script, with screenshots:** silhouette through a roof, an interior wall and
an outdoor wall; arrows appear only for moving guards and grow when closer. No Console errors.
**Not tested:** by hand, or with the camera in the angled-to-top-down toggle (R).
**Known:** the bow is not covered by the draw-order fix, so a silhouette can paint over it. Standing
guards give no arrow.

**Tuning:** `SilhouetteSense` Range on the Player; Near and Far Distance and Ring Radius on
`PLACEHOLDER_ThreatMarkers`.

## 2026-11-30, 02:14 to 02:21: Placeholder list, limited bolts, bodies (step C)

**New doc:** `Docs/Placeholders.md`, every placeholder with where to edit it.

**Bolts**
- `Player/PlayerAmmo`: five carried; pools the landed pickups. Without it, bolts are unlimited.
- `Combat/BoltPickup` and `Prefabs/PLACEHOLDER_BoltPickup`: walk over to collect, 0.5 s after
  landing.
- `Combat/Bolt`: new `LandingPoint`, also set when it hits a guard (the floor by the body).
- `Player/PlayerRanged`: uses a bolt per shot; the aim line dims when empty.
- `UI/AmmoHud` on `PLACEHOLDER_AmmoHud`, bottom left; flashes red when shooting empty.

**Bodies**
- `GuardKnockout`: keeps a list of downed guards; a landing body emits a `BodyFall` noise (7 m).
- `Enemies/GuardBodySpotter` (on `Prefabs/Guard`): sees a body in the vision cone, within 9 m, for
  0.4 s.
- `GuardBrain.ReportBody`: shout (unless already searching), then search around the body. Each
  guard reacts to a body once.
- `GuardHearing`, `NoiseDebugView`, `NoiseKind`: know the new noise. `GuardAudio`: alert cue on
  finding a body.

**Why:** ammo, pickup and counter are separate pieces joined by events. Body spotting is its own
sense next to vision and hearing; the brain still makes the decision.

**Tested in Play mode by script, with a virtual gamepad:** five shots, sixth refused with warning,
all five collected; a shot guard leaves a bolt that can be collected; a guard heard a body fall,
found it, shouted, and a second guard came to search. No Console errors.
**Not tested:** by hand, mouse shooting, body behind cover, restart with bolts on the ground.
**Known:** a landed bolt can be hidden by a bush.

**Tuning:** Max Bolts (Player), Fall Noise Radius and Sight Range Fraction (`Prefabs/Guard`).
Unity's Run In Background setting was switched on for testing and switched back off.

## 2026-11-30, 02:27 to 02:41: Bigger compound (step D)

**Scene `Level_Compound`** rebuilt under `Level` (the small mock-up is in git, commit `3d3dd88`):
- 64 x 56 m, at least 6 m between buildings and the outer wall. Inner wall with four ways through.
- Storage (5 rooms), Barracks (4), Office (5), new Workshop (3). 17 rooms, 29 doors.
- 12 guards, 11 routes, 38 hiding bushes, short walls for peeking. See `Docs/LevelPlan.md`.
- Wider pale caps on every wall (`PLACEHOLDER_WallCap`).
- Papers now on a desk in the last office room, watched by a standing guard.
- New NavMesh `NavMesh-Level-3.asset`; the unused `NavMesh-Level-2.asset` was deleted.
- Ground plane moved under the new area; fountain sound moved to the courtyard.

**Armory props** (Daniel Mistage pack): the pack's `BASIC MATERIAL` now uses `Custom/ToonLitTextured`
with its texture, and its three glow materials use `Custom/ToonLit`, so **every** prefab in the pack
is toon. In the scene, each placed prop has the pack's colliders switched off and one box collider.

**Fixed:** roofs looked black from outside because room volumes reached above them. Room boxes now
stop at 2.15 m.

**Why one box per prop:** some pack props carry up to 67 colliders. One box is cheaper and easier to
reason about for sight and pathfinding.

**Checked:** 28 of 28 places reachable, 29 of 29 doorways clear, all patrol legs connected; in Play
mode all guards walked their routes for 70 s without getting stuck; papers pick up and escape wins;
no Console errors; about 59 fps in the editor.
**Not tested:** difficulty and timing by hand, a build.

**To adjust:** move guards or the `Point` objects under `PatrolRoutes`. After moving walls or
furniture, rebake the `NavMesh` object.

## 2026-11-30, 02:49 to 03:09: Grass, game feel, screen effects, music

Done while Bertram got ready for bed. All in `Level_Compound`.

**Music**
- `Audio/CombatMusic`: "The Assassin" while calm (0.3), crossfading to "Metal Battle" in combat
  (0.33). The calm track carries on across restarts. Clips set to stream.
- New `Enemies/CombatState` decides "in combat" for both music and screen effects.
- "Pursuit of the Death" is no longer used by this level.

**Grass**
- `GrassManager` on again: 56875 blades over 104 x 100 m.
- `GrassSpawner`: no grass in buildings, under solid objects or on the exit marker.

**Feel** (`Scripts/Feel`, objects under `Effects`)
| Moment | What happens |
|---|---|
| Shot | Muzzle puff, small shake, rumble, trail on the bolt |
| Bolt hits scenery | Sparks and dust, small shake |
| Guard hit | 0.11 s hit-stop, big shake, blood burst and spatter, rumble |
| Body lands | Dust, blood pool that spreads, shake if close |
| Spotted / caught | Shake and rumble |
| Walking, dashing | Dust |
| Bushes | Leaves on entering and while moving |
| Bolt collected | Sparkle |

- Blood is a list of circles read by the ground, scenery and grass shaders (`BloodStains.hlsl`),
  up to 96; the oldest is reused.
- `StealthVignette`: edges darken and colour drains with crouching and hiding.
- `CombatEffects`: chromatic aberration, lens pinch, contrast, red heartbeat vignette. No radial
  blur (the pipeline has none built in).
- Gamepad rumble lives in `PlayerInputReader`, the only script using the Input System.

**Other changes**
- Landed bolts float, spin and bob, so grass doesn't hide them.
- Silhouette render queue 2455, above grass.
- **Day cycle slowed 100x in this level** (`DayNightManager` day length 840 to 84000, cloud speed 10
  to 1000 so clouds move as before). Sunset came about two minutes into a run and the screen went
  nearly black. To undo: set 840 and 10.

**Tested in Play mode by script, with screenshots:** blood, vignette in a bush, combat effects and
music crossfade, no grass indoors, five shots and all collected, win path. About 60 fps in the
editor. No Console errors.
**Not tested:** by hand (shake strength, hit-stop feel, rumble), by ear (music levels), a build.

**Tuning:** shake, stutter and bush values on `Effects` (Feel Director); each `Burst_` child for
particles; `Blood Stains`, `StealthVignette`, `CombatEffects` and `Audio/Music` for the rest.

## 2026-11-30, 03:21 to 03:51: Exit arrow, tutorial, pause, day and night, main menu, build

Done while Bertram slept.

**Exit arrow** (`UI/ExitMarker`): after the papers, a green arrow circles the player toward the exit
with the distance; it hovers over the exit once that is on screen.

**Tutorial** (`Scripts/Tutorial`): one tip fades in at a time and waits for the action; no pausing.
Tips for bushes, spent bolts, doors and the papers jump the queue. Done tips stay done after a
restart; a new game from the menu starts over.

**Pause** (`UI/PauseMenu`, Start or Esc): resume, restart, tips on/off, main menu. New `Menu` action
map in `PlayerControls`. On the win screen, Start or Esc goes to the menu.

**Day and night** (`Scripts/World`)
- `GameSettings` carries the menu choice; `TimeOfDaySetter` (on `TimeOfDay`) applies it.
- `GlowLight` and `GlowLights.hlsl`: warm light for the toon shaders, up to 24 at once.
- `NightLights` in the level: 7 street lamps, 11 new wall torches and the camp fire. Looks only;
  guards see the same.

**Main menu** (new scene `MainMenu`): night campfire, the character posed sitting with arms around
the knees, fireflies, calm music, three buttons. `Menu/MainMenu`, `Menu/Breathing`.

**Build**
- Build order: `MainMenu`, `Level_Compound`; the two test scenes are unticked.
- **A build was failing:** `KenneyMaterialTool.cs` used editor code outside an `Editor` folder. Moved
  to `Assets/Editor/`.
- Test build in `Builds/DemoDay/SC-Prototype.exe` (162 MB, ignored by git): succeeded with 0 errors
  (shader warnings only), started and ran 14 s with nothing in its log.
- The build had switched Unity services on and left an empty `Assets/Resources`; both undone. It also
  rewrote some shader-stripping values in `PC_RPAsset`, which is normal.

**Tested in Play mode by script:** menu to night level, pause and resume with the gamepad, exit
arrow, win, Start back to menu, day level, menu button from pause, tips advancing with input.
**Not tested:** by hand, mouse clicks on the menus, keyboard, the level inside the build.
**Note:** red errors from `SilhouetteSense` and `PlayerInputReader` around 03:39 in the editor log
came from recompiling during Play mode while testing. Clear the Console.

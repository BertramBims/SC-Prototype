# Placeholders

Everything standing in for Bertram's own wording, art or sound. Tick each one off when replaced.
**Keep this list updated whenever a placeholder is added.** Last checked 2026-11-30 03:51.

**Editing text:** open the scene, select the object in the Hierarchy and change the field in the
Inspector. Changing the default in a script does **not** change what is saved in the scene.
Items marked **(unmarked)** don't have the word `PLACEHOLDER` in them, so searching won't find them.

## 1. Text: scene `MainMenu`

| Done | Where | Current text |
|---|---|---|
| [ ] | `PLACEHOLDER_MainMenu/Title` | "PLACEHOLDER: title" |
| [ ] | `PLACEHOLDER_MainMenu/DayButton/Label` | "PLACEHOLDER: play (day)" |
| [ ] | `PLACEHOLDER_MainMenu/NightButton/Label` | "PLACEHOLDER: play (night)" |
| [ ] | `PLACEHOLDER_MainMenu/ExitButton/Label` | "PLACEHOLDER: exit game" |

## 2. Text: scene `Level_Compound`

### Objectives: `PLACEHOLDER_ObjectiveHud` > Objective Hud

| Done | Field | Current text |
|---|---|---|
| [ ] | Take Papers Text | "PLACEHOLDER: take the papers" |
| [ ] | Escape Text | "PLACEHOLDER: escape" |
| [ ] | Unseen Text | "PLACEHOLDER optional: stay unseen" |
| [ ] | Spotted Text | "PLACEHOLDER optional: stay unseen (failed)" |

### End screens: `PLACEHOLDER_LevelEndScreen` > Level End Screen

| Done | Field | Current text |
|---|---|---|
| [ ] | Caught Title | "PLACEHOLDER: caught" |
| [ ] | Escaped Title | "PLACEHOLDER: escaped" |
| [ ] | Unseen Result | "PLACEHOLDER: never seen" |
| [ ] | Spotted Result | "PLACEHOLDER: you were seen" |
| [ ] | Gamepad Continue | "PLACEHOLDER: X to play again, Start for the menu" |
| [ ] | Keyboard Continue | "PLACEHOLDER: F to play again, Esc for the menu" |

### Tutorial tips: `PLACEHOLDER_Tutorial` > Tutorial Tips > Tips

Each element has a gamepad and a keyboard text.

| Done | Element | Gamepad | Keyboard |
|---|---|---|---|
| [ ] | 0 | Left Stick to move | WASD to move |
| [ ] | 1 | D-Pad Left / Right to rotate the camera | Q / E to rotate the camera |
| [ ] | 2 | D-Pad Down to zoom, D-Pad Up to look from above | Scroll to zoom, R to look from above |
| [ ] | 3 | B to crouch. Crouching is quiet | C to crouch. Crouching is quiet |
| [ ] | 4 | A to dash. Dashing is loud | Left Shift to dash. Dashing is loud |
| [ ] | 5 | Push the Right Stick to aim, RB to shoot | Hold Right Mouse to aim, Left Mouse to shoot |
| [ ] | 6 | Arrows around you point to guards you can hear | same |
| [ ] | 7 | Crouch in a bush to hide | same |
| [ ] | 8 | You carry five bolts. Walk over one to take it back | same |
| [ ] | 9 | X to use | F to use |
| [ ] | 10 | Follow the green arrow to get out | same |

All of them start with "PLACEHOLDER: ".

### Pause menu: `PLACEHOLDER_PauseMenu`

| Done | Where | Current text |
|---|---|---|
| [ ] | `Panel/Title` | "PLACEHOLDER: paused" |
| [ ] | `Panel/ResumeButton/Label` | "PLACEHOLDER: resume" |
| [ ] | `Panel/RestartButton/Label` | "PLACEHOLDER: restart level" |
| [ ] | `Panel/MenuButton/Label` | "PLACEHOLDER: main menu" |
| [ ] | Pause Menu > Tips On Text | "PLACEHOLDER: tips on" |
| [ ] | Pause Menu > Tips Off Text | "PLACEHOLDER: tips off" |

### Other text

| Done | Where | Current text |
|---|---|---|
| [ ] | `Level/Markers/PLACEHOLDER_ThePapers` > Papers Pickup > Prompt | "PLACEHOLDER Take" |
| [ ] | `Prefabs/Buildings/Door.prefab` > Door > Open Prompt **(unmarked)** | "Open Door" (your suggestion, confirm) |
| [ ] | same > Close Prompt **(unmarked)** | "Close Door" (added by Claude, not approved) |
| [ ] | `Scripts/Enemies/DetectionIndicator.cs` **(unmarked)** | The "?" and "!" above guards |
| [ ] | `Scripts/UI/ExitMarker.cs` **(unmarked)** | The distance, "26 m" |

Changing the door prefab updates all 29 doors.

## 3. Interface graphics

Gray boxes, code-drawn triangles and Unity's default font.

| Done | Where | What |
|---|---|---|
| [ ] | `PLACEHOLDER_MainMenu`, `PLACEHOLDER_PauseMenu` | Menu buttons and highlight colour |
| [ ] | `PLACEHOLDER_ObjectiveHud` | Objective box and font |
| [ ] | `PLACEHOLDER_LevelEndScreen` | Caught and escaped screen |
| [ ] | `PLACEHOLDER_Tutorial` | Tip box |
| [ ] | `PLACEHOLDER_AmmoHud` | Bolt counter: squares and backing |
| [ ] | `PLACEHOLDER_ThreatMarkers/PLACEHOLDER_Arrow` | Threat arrow |
| [ ] | `PLACEHOLDER_ExitMarker/PLACEHOLDER_ExitArrow` | Green exit arrow |
| [ ] | `Prefabs/UI/PLACEHOLDER_InteractPrompt` | Button prompt: blue X or F key, and its box |
| [ ] | `Materials/MAT_GuardSilhouette` **(unmarked)** | Silhouette colour |

## 4. Objects and effects

| Done | Where | What |
|---|---|---|
| [ ] | Scene `MainMenu`, `Campsite/SittingCharacter` **(unmarked)** | Sitting pose built by code, no animation (only the head breathes) |
| [ ] | `Level/Markers/PLACEHOLDER_ThePapers` | The papers: a pale box |
| [ ] | `Level/Markers/PLACEHOLDER_ExitZone` | Exit: a green slab |
| [ ] | `PLACEHOLDER_Roof` under each building | Flat roofs made of floor tiles |
| [ ] | `PLACEHOLDER_WallCap` and `Materials/PLACEHOLDER_WallCap` | Pale strip on top of walls |
| [ ] | `Prefabs/PLACEHOLDER_Fire` | Campfire and torch flames, embers, smoke |
| [ ] | `Prefabs/PLACEHOLDER_Bolt`, `PLACEHOLDER_BoltPickup` and their materials | Bolts: boxes, with a plain trail |
| [ ] | Player > `PLACEHOLDER_AimLine` | Aim line |
| [ ] | `PLACEHOLDER_Crossbow` in the player model prefabs (Hooded, Cloth, GanzSe) | A bow turned sideways |
| [ ] | `Effects/Burst_*` and Blood Stains **(unmarked)** | Square particles and shader-drawn blood |
| [ ] | `Scripts/Enemies/GuardKnockout.cs` | Tip-over fall, capsule models only |
| [ ] | `PrototypeEnvironmentScene`, `PLACEHOLDER_TestHouse` | Old test scene, not in the build |

## 5. Sound stand-ins (unmarked)

Edit the assets in `Assets/Audio/Cues`.

| Done | Cue | Standing in with |
|---|---|---|
| [ ] | `SFX_Shot` | A magic swoosh pitched up; there is no bow sound |
| [ ] | `SFX_GuardAlert` | A reversed magic sound; there is no guard voice. Also plays when a body is found |
| [ ] | (none yet) | Silent: campfires, menu buttons, guard turning suspicious, doors, picking up bolts or papers, shooting empty |

The other sounds and both music tracks come from your imported packs. Keep their pack names for
credits (see `Docs/WorkLog.md`, 00:45 entry), and note the sources of the two `NewMusic` tracks.

## Not placeholders, but check before showing

- The product name in a build is `SC-Prototype`, the company `DefaultCompany`
  (Edit > Project Settings > Player).

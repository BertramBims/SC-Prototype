# Placeholders

Everything standing in for Bertram's own wording, art or sound. Tick each one off when replaced.
**Keep this list updated whenever a placeholder is added.** Last checked 2026-11-30 03:09.

To jump to one, type `PLACEHOLDER` in the search box of the Hierarchy or Project window. Items
marked **(unmarked)** don't have that word in their name or text, so searching won't find them.

## Text

Scene `Level_Compound` unless noted. Edit in the Inspector; changing the default in a script does
**not** change what is already saved in the scene.

| Done | Where to edit | Field: current text |
|---|---|---|
| [ ] | `PLACEHOLDER_ObjectiveHud` > Objective Hud | Take Papers Text: "PLACEHOLDER: take the papers" |
| [ ] | same | Escape Text: "PLACEHOLDER: escape" |
| [ ] | same | Unseen Text: "PLACEHOLDER optional: stay unseen" |
| [ ] | same | Spotted Text: "PLACEHOLDER optional: stay unseen (failed)" |
| [ ] | `PLACEHOLDER_LevelEndScreen` > Level End Screen | Caught Title: "PLACEHOLDER: caught" |
| [ ] | same | Escaped Title: "PLACEHOLDER: escaped" |
| [ ] | same | Unseen Result: "PLACEHOLDER: never seen" |
| [ ] | same | Spotted Result: "PLACEHOLDER: you were seen" |
| [ ] | same | Gamepad Continue: "PLACEHOLDER: press X to play again" |
| [ ] | same | Keyboard Continue: "PLACEHOLDER: press F to play again" |
| [ ] | `Level/Markers/PLACEHOLDER_ThePapers` > Papers Pickup | Prompt: "PLACEHOLDER Take" |
| [ ] | `Prefabs/Buildings/Door.prefab` > Door **(unmarked)** | Open Prompt: "Open Door" (your suggestion, confirm) |
| [ ] | same **(unmarked)** | Close Prompt: "Close Door" (added by Claude, not approved) |
| [ ] | `Scripts/Enemies/DetectionIndicator.cs` **(unmarked)** | The "?" and "!" above guards |

Changing the door prefab updates all 29 doors in the level.

## Interface graphics

Gray boxes, a code-drawn triangle and Unity's default font.

| Done | Where | What |
|---|---|---|
| [ ] | `PLACEHOLDER_ObjectiveHud` | Objective box and font |
| [ ] | `PLACEHOLDER_LevelEndScreen` | Caught and escaped screen |
| [ ] | `PLACEHOLDER_AmmoHud` | Bolt counter: squares and backing |
| [ ] | `PLACEHOLDER_ThreatMarkers/PLACEHOLDER_Arrow` | Threat arrow (shape in `Scripts/UI/TriangleGraphic.cs`) |
| [ ] | `Prefabs/UI/PLACEHOLDER_InteractPrompt` | Button prompt: blue X or F key, and its box |
| [ ] | `Materials/MAT_GuardSilhouette` **(unmarked)** | Silhouette colour |

## Objects in the world

| Done | Where | What |
|---|---|---|
| [ ] | `Level/Markers/PLACEHOLDER_ThePapers` | The papers: a pink box |
| [ ] | `Level/Markers/PLACEHOLDER_ExitZone` | Exit: a green slab |
| [ ] | `PLACEHOLDER_Roof` under Storage, Barracks, Office and Workshop | Flat roofs made of floor tiles |
| [ ] | `PLACEHOLDER_WallCap` objects on every wall, and `Materials/PLACEHOLDER_WallCap` | Pale strip on top of walls (colour on the material) |
| [ ] | `Prefabs/PLACEHOLDER_Bolt` and `Materials/PLACEHOLDER_Bolt` | Flying bolt: a box |
| [ ] | `Prefabs/PLACEHOLDER_BoltPickup` and `Materials/PLACEHOLDER_BoltPickup` | Landed bolt: a pale box |
| [ ] | Player > `PLACEHOLDER_AimLine` and `Materials/PLACEHOLDER_AimLine` | Aim line |
| [ ] | `PLACEHOLDER_Crossbow` in the player model prefabs (`Prefabs/Characters/Models`: Hooded, Cloth, GanzSe) | A bow turned sideways, standing in for a crossbow |
| [ ] | `Scripts/Enemies/GuardKnockout.cs` | Tip-over fall, only used by the capsule models |
| [ ] | `Effects/Burst_*` **(unmarked)** | Particles are plain coloured squares: muzzle, sparks, dust, blood, leaves, sparkle |
| [ ] | `Effects` > Blood Stains **(unmarked)** | Blood shape and colour, drawn by a shader |
| [ ] | `Materials/MAT_Vfx` and the trail on `Prefabs/PLACEHOLDER_Bolt` | Plain bolt trail |
| [ ] | Scene `PrototypeEnvironmentScene` and `Prefabs/Buildings/PLACEHOLDER_TestHouse` | Test house and its roof (old test scene) |

## Sound stand-ins (unmarked)

Edit the assets in `Assets/Audio/Cues`.

| Done | Cue | Standing in with |
|---|---|---|
| [ ] | `SFX_Shot` | A magic swoosh pitched up; there is no bow sound |
| [ ] | `SFX_GuardAlert` | A reversed magic sound; there is no guard voice. Also plays when a body is found |
| [ ] | (none yet) | Silent: guard turning suspicious, doors, picking up bolts or papers, shooting empty |

The other cues use clips from the imported packs, tuned by Bertram. Keep their pack names for
credits (see `Docs/WorkLog.md`, 00:45 entry).

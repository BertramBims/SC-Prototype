# Guard AI — Plan

First enemy for the stealth game. Goal: test the stealth loop (speeds, noise, crouch, hiding) with a deliberately simple guard that *seems* smart.

## Decisions
- **Caught:** for now, the player respawns at a checkpoint (`PlayerRespawner`). Final game: being caught starts combat (guards shoot / attack).
- **Alerting others = a shout through the noise system** (`NoiseKind.Alarm`, 15 m, walls muffle it). Only an Alert guard (100% certain) shouts, on entering Alert and every 6 s while he still sees the player.
- **Guards who hear a shout go to Search** at the shout's position. They never go straight to Alert; they must see the player themselves.
- **Vision cones:** only shown during Ether / True Sight. A minimap showing cones is a possible later feature → cone *data* (range, angle) lives on `GuardVision`; drawing it is a separate component.
- **Difficulty:** start generous; every number lives in a `GuardProfile` ScriptableObject.
- **Only sight makes a guard certain:** hearing can raise the meter to at most 0.9 (`maxHearingAwareness`).
- **Surface-based footstep noise** (carpet/gravel): good idea, deliberately postponed.
- **Later idea: alarm bells.** An Alert guard runs to a bell and rings it → a huge `AlarmBell` noise through the same system. Fits the Interaction slice (bells as interactables guards can use; the player could also sabotage them).
- **Post guards** = guards with no PatrolRoute. Their post is where they're placed in the scene (`homePosition` / `homeForward`); Patrol walks them back there if they're off it.
- **Open question:** after a chase, patrol guards currently rejoin at the *nearest* route point. Alternative: resume at the point they left from (more predictable for the player — Claude leans toward this). Not decided yet.
- No models/animations yet: capsule guards with a "nose".

## Behaviour: state machine
Patrol → Suspicious → Alert → Search → Return → Patrol (Suspicious with nothing found → Return; hearing a shout → Search)

| State | Behaviour |
|---|---|
| Patrol | Route guards: walk route; at points wait (±20% random), face the point's direction, glance left/right. Post guards: walk back to post if off it, face home direction, glance |
| Suspicious | Stare at the stimulus while it's visible; after the reaction time walk over; look around 3 s → Return. A new stimulus restarts the stare |
| Alert | Flinch 0.3 s, shout, chase (repath 5×/s, re-shout every 6 s while seeing); within catch distance = caught → Return. Lost sight → run to point of interest → Search (meter lowered to 0.7) |
| Search | Go to the center, then 3 random NavMesh points within 6 m, looking around 2.5 s at each; a glimpse stops him to stare; a new stimulus re-centers the search; max 25 s → Return |
| Return | Meter reset; walk back to nearest patrol point (or post) → Patrol. Becomes Suspicious if he notices something |

The brain tracks `handledStimulusTime`; anything in `GuardAwareness.LastStimulusTime` newer than that counts as "something new".

## Arrival (GuardMotor.HasArrived)
- Arrived if: no path, or within stopping distance + 0.05 m, **or** within 1 m and moving < 0.1 m/s for 0.75 s ("stuck" arrival). The stuck rule handles two guards wanting the same spot and points just out of reach (fixed 2026-11-19).
- Keep patrol points ≥ 0.5 m from walls.

## Awareness meter (0–1)
- Seeing the player fills it: rate = visibility / `secondsToAlertUpClose` (0.9 s at visibility 1).
- Visibility = distance factor (1 up close → 0.25 at max range) × crouch 0.6 × standing still 0.7 × peripheral 0.3.
- Hearing adds suspicion per noise (footstep 0.35, dash 0.5, alarm 0.6; halved at the edge of earshot), capped at 0.9.
- Drains at 0.25/s after 1.5 s with no stimulus.
- ≥ 0.3 → Suspicious, 1.0 → Alert.
- Indicator above the head: "?" white → yellow, red "!" when Alert (placeholder TMP text; final icons drawn by Bertram).

## Vision rules
1. Within range (12 m) and cone (90° full, flat wedge on the floor).
2. Line of sight: linecasts from eye (1.6 m) to target head and chest; either visible = seen. Own layers excluded automatically. Bushes use `IsHidden`.
3. `IsHidden` protects, except within 1.5 m, or if the guard saw the target un-hidden within the last 5 s.
4. Peripheral: within 2 m outside the cone → 0.3 visibility.
5. Checked 10× per second.

## Hearing
- `NoiseEvents` (static hub): `Emit(NoiseEvent)` / `NoiseMade`. `NoiseEvent` = position, radius, `NoiseKind` (Footstep, Dash, Alarm; later Distraction, Door, Combat, AlarmBell), source.
- `PlayerNoiseEmitter`: footstep per stride (walk 1.6 m, crouch 1.0 m) at `PlayerMovement.CurrentNoiseRadius` (6 m / 1.5 m); dash noise 7 m.
- `GuardHearing`: radius × sensitivity, × 0.5 through walls. Raises `NoiseHeard` (the brain listens for Alarm).
- `NoiseDebugView`: noise circles in the Scene view (yellow footstep, orange dash, pink alarm).

## Debug views
- Select a guard: vision cone (yellow), peripheral (orange), close range (red), line to target; path (white) and destination (magenta) in Play mode.
- State label above every guard in the Scene view while playing.

## Scripts
| Script | Namespace | Job |
|---|---|---|
| `Guard` | Enemies | Root component: holds the `GuardProfile` |
| `GuardProfile` (SO) | Enemies | All tuning numbers, incl. Alarm, Search and Variation sections |
| `PatrolRoute` | Enemies | Waypoints, wait times, Loop / PingPong, gizmos |
| `GuardMotor` | Enemies | NavMeshAgent wrapper: MoveTo, Stop, LookTowards, TryGetRandomPointNear, stuck-aware HasArrived |
| `GuardBrain` | Enemies | The state machine (5 states) |
| `GuardVision` | Enemies | Cone, range, line of sight, hidden rules → `Visibility` |
| `GuardHearing` | Enemies | Noise events → awareness, `NoiseHeard` |
| `GuardAwareness` | Enemies | Meter, point of interest, `AddStimulus` (with cap) / `LowerTo` / `ResetAwareness` |
| `DetectionIndicator` | Enemies | ? / ! above the head (placeholder) |
| `StealthTarget` | Stealth | On the player: head/chest points, IsHidden, posture, `Caught`; static registry `All` |
| `NoiseEvents`, `NoiseEvent`, `NoiseKind` | Stealth | The noise message system |
| `PlayerNoiseEmitter` | Stealth | Player footsteps + dash noise |
| `NoiseDebugView` | Stealth | Debug circles |
| `PlayerRespawner` | Player | Teleports to checkpoint on `Caught` (temporary) |

## Sub-slices
1. ✅ Patrol (2026-11-17)
2. ✅ Vision + awareness + indicator + Suspicious/Alert + caught → respawn (2026-11-17)
3. ✅ Hearing (2026-11-19)
4. ✅ Search + Return + shouting + variations + post guards + stuck-arrival fix (2026-11-19)

## Known next steps / tech debt
- Decide: rejoin nearest point vs. resume where left off (see Decisions).
- `GuardBrain` is ~480 lines with 5 states. When combat states arrive (Attack, TakeCover, Flee), refactor to **one class per state** (IGuardState with Enter / Update / Exit).
- Possible later variations: random pauses mid-route, glancing toward quiet noises without becoming Suspicious, "wary" Return (meter fills faster for a while).
- A visible cue when a guard shouts (so arriving guards don't feel unfair); line text written by Bertram.

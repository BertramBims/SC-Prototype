# Level Plan: The Compound

Draft 1, 2026-11-30 01:30. Nothing built yet. **Reference images not received yet**, so there is no
floor layout in this draft.

## Brief (from Bertram)

Find **The Papers**, needed to forge numbers, at the far end of a compound, perhaps in an office.

## Requirements and what we have

| Requirement | Today | Still needed |
|---|---|---|
| Standing and patrolling guards | Done | Placing, routes, timing |
| A path through unseen, with waiting | Patrol waits exist | Layout and timing |
| Corridors, walls, rooms, corners | Interior view, doors, village pieces | Building it |
| Storage / side rooms to hide in | Walls and doors block sight | Rooms and props |
| Bushes and plants to hide in | Hiding zones exist | Placing |
| Lit and dark areas | Nothing | **New: lantern light** |
| Shoot lanterns: darker, guards see less, noise | Bolt can hit things | **New: breakable lantern** |
| Shoot metal pots as distraction | Distraction noise exists | **New: noisy prop** |
| Papers | Interact button exists | **New: pickup, win screen** |

Props found in the project: pots, cauldrons, anvil, buckets, torches, lamps, tables, books and
scrolls (Daniel Mistage pack, needs a toon check), crates and barrels, shrubs and hedges.

## New scripting

1. **Noisy prop** (small). Hit by a bolt: its own metal sound, distraction noise with a wider
   radius.
2. **The Papers** (small). Interact to take: win screen (`PLACEHOLDER` text) and restart.
3. **Breakable lantern** (small). Hit: light off, glass noise guards investigate.
4. **Light and visibility** (large, riskiest).
   - Our toon shaders only use the main light, so a normal point light would not show.
   - Proposal: one list of lanterns feeds both the shaders (what you see) and the guards (how well
     they see you), the same pattern as the room darkening.
   - In darkness guards see you much less, but still up close.
   - Light must not leak through walls: indoor lanterns stay inside their room.

**Cut line:** if item 4 is not working in time, lanterns still break and make noise, with no
effect on guard sight.

## Level flow (proposal, to be matched to the images)

| Zone | Teaches or tests | Guards |
|---|---|---|
| 1. Outside the wall | Bushes, moving unseen | 1 standing |
| 2. Yard | Waiting out a patrol, shooting a pot | 1 patrol, 1 standing |
| 3. Storage building | Interior view, doors, hiding | 1 patrol |
| 4. Lit courtyard | Break lanterns or time the route | 1 patrol, 1 standing |
| 5. Office building | Corridor, side rooms, **The Papers** | 1 standing |

Every guarded spot should have at least two answers: wait, distract, go around, or shoot.

## Technical limits

- Ground floor only. 2 m grid, walls 2 m high, door gaps 1.4 m.
- At most 32 rooms (corridors inside buildings count).
- Guards see 12 m in a 90 degree cone, so spaces need room for that.
- NavMesh rebake after every layout change.

## Steps

| Step | Content | Estimate |
|---|---|---|
| 1. Mock-up | Walls, rooms, doors, guards, routes, start, goal. Walk it | 30 min |
| 2. Must-haves | Papers and win screen, noisy props | 25 min |
| 3. Light | Lantern light, breaking, guard visibility | 45 min |
| 4. Dressing | Interiors, plants, props | 30 min |
| 5. Tweak | Timing, difficulty, extra features | 30 min or more |

Total about 2 h 40 min. Feature freeze is 08:30.

## Decisions (2026-11-30 01:35)

- References received: two stealth level mock-ups (looping corridors around a courtyard with
  bushes, side rooms, cover rows, an office with a desk).
- New scene, built with the Modular Village pieces.
- **Win: take The Papers, then escape.**
- Show objectives, with an optional one: do it without being seen.
- Caught: the level restarts. No combat today.
- Lantern light is postponed.

## Updated steps

| Step | Content | State |
|---|---|---|
| 1. Mock-up | `Scenes/Level_Compound` | Built, waiting for Bertram's review |
| 2. Rules | Restart when caught, The Papers, exit zone, objective display, "unseen" tracking, win screen | Next |
| 3. Distractions | Noisy metal props | |
| 4. Dressing | Interiors, props, grass, real roofs | |
| 5. Tweak | Timing, difficulty, extras | |
| Later | Lantern light and breakable lanterns | Postponed |

All on-screen wording (objectives, win screen) is Bertram's to write.

## Playtest 1 (2026-11-30, about 01:45)

| Feedback | Cause | Proposal |
|---|---|---|
| Too easy | Few guards; kills are free | More guards (6 to about 10), consequences for kills |
| Killed every guard, nobody reacted | A downed guard emits no noise, and guards cannot see bodies | Body fall makes a short-range noise; a guard who sees a body shouts and searches |
| Can't tell where guards are behind doors | Guards in other rooms are not drawn at all | Flat silhouette through walls within about 6 m |
| Chainmail has no readable direction | Audio only | HUD markers around the player toward moving guards, stronger when closer |
| Too little room between buildings and outer wall | Gaps of 2 to 4 m | About 60 x 52 m, gaps of at least 6 m |
| Walls blend into wood floors | Wall tops are only 0.11 m wide from above | Wider dark cap on top of every wall |

Works well: patrols feel fair, corridor sizes are good, the barracks are fun to explore.

Approved order (2026-11-30 01:50):

| Order | Content | State |
|---|---|---|
| A | Rules: restart when caught, The Papers, exit, objectives, win screen | Built and play-tested by script |
| B | Guard silhouettes and threat markers | Done |
| C | Limited bolts, and bodies get noticed | Built, waiting for Bertram's playtest |
| D | Bigger compound, more guards, wall caps, retune | Built, waiting for Bertram's playtest |

Decision (Bertram): the player carries **5 bolts** and can pick up shot bolts once they have
landed.

A bolt that hits a guard can be taken back from the body. Walking over a bolt picks it up.

"Spotted" means a guard went Alert. Suspicion alone does not fail the optional objective.

All placeholder wording, graphics and sounds are listed in [Placeholders.md](Placeholders.md).

## Current layout: 64 x 56 m (2026-11-30 02:40)

```
   +----------------------------------------------------------------+
   |  wagon   bushes          north back              wagon         |
   |  [ GARDEN ]   [ OFFICE: Records Study Library PAPERS ]  TRAIN- |
   |  [ walls  ]   [ -------------- corridor ------------ ]   ING   |
   |        ----                                      ----          |
   |  west  [ STORAGE   ]   [ COURTYARD ]   [ BARRACKS  ]    east   |
   |  lane  [ 5 rooms   ]   [   well    ]   [ 4 rooms   ]    lane   |
   |                            gate         [ WORKSHOP ]           |
   +-- gap -------------------=    =---------[ 3 rooms  ]---- gap --+
   |   entry yard: short walls, crates, bushes, campfire            |
   +---=  main gate  =----------------------------------------------+
         start / exit
```

Four ways from the entry yard into the compound: west gap, central gate, through the workshop, east
gap. Three ways into the office: two front doors, west door, plus a back door to the north.

| Guard | Behaviour |
|---|---|
| Entry | Walks the entry yard |
| Gate | Moves between the central gate and a spot west of it |
| Courtyard | Loops the courtyard |
| West lane, East lane | Walk the outer lanes |
| Storage | Paces the storage corridor |
| Barracks | Paces the mess hall |
| Workshop | Paces the smithy |
| Garden | Loops the north-west garden |
| Office front | Walks in front of the office |
| Office corridor | Paces the office corridor |
| Papers sentry | Stands in the last room, facing the desk with The Papers: lure or shoot to get them unseen |

## Mock-up layout (48 x 42 m, replaced)

```
   +--------------------------------------------------+
   | back garden        [ OFFICE: Records Study PAPERS]|
   = side gate          [ ------- corridor --------- ]|
   |                                  sentry          |
   | [STORAGE    ]    [ COURTYARD   ]   [ BARRACKS   ]|
   | [ stores|cor]    [ well, bushes]   [ bunks      ]|
   | [ hall      ]    [             ]   [ mess hall  ]|
   |        <------- yard patrol ------->             |
   |  bushes, crates, carts                           |
   +----== main gate ----------------------------------+
        start / exit
```

| Guard | Behaviour |
|---|---|
| Yard | Walks west-east across the entry yard, waits 3 s at each end |
| Courtyard | Loops the courtyard |
| Storage | Paces the storage corridor |
| Office corridor | Paces the office corridor, waits 5 s |
| Sentry, office front | Stands watching west toward the south-west office door |
| Sentry, mess hall | Stands in the barracks facing west |

Routes to The Papers: through the courtyard to either south office door, or through storage and
the back garden to the west office door.

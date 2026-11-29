# Still Cursed — Project Instructions

3D, story-driven fantasy action-adventure stealth game with an angled top-down orthographic camera, rendered as pixel art
(based on bababuyyy's isometric pixel pipeline). Currently a **proof of concept**.
Solo developer: Bertram, a game-dev student. He wants to **learn while building**.

## Environment
- Unity 6 (6000.3.x), URP. PC build. **Keyboard + mouse and gamepad are both supported;** every new action needs both bindings.
- **New Input System only.** Never use `Input.GetKey` / `Input.GetAxis`.
- Unity 6 APIs: `Rigidbody.linearVelocity` (not `.velocity`), `FindObjectsByType` / `FindFirstObjectByType`.
- The player uses a `CharacterController`, guards use `NavMeshAgent`. The camera is the custom `CameraRigController`, not Cinemachine.
- If unsure whether an API exists in Unity 6, say so. Don't guess.

## Player architecture
- `PlayerInputReader` is the only script that touches the Input System.
- One MonoBehaviour per feature. `PlayerMovement` is the only script that calls `controller.Move`.
- Exclusive actions (dash, shoot, later vault…) go through `PlayerActionController` (`TryBegin` / `End`).

## Code style
- PascalCase: classes, methods, properties, events, constants. camelCase: **private fields (no underscore)**, parameters, locals.
- Interfaces start with `I` (`IDamageable`). Booleans read as questions (`isCrouching`, `canDash`).
- Inspector fields are `[SerializeField] private`, never public. Expose values with read-only properties: `public float CurrentHealth => currentHealth;`
- Use `[Header]`, `[Tooltip]`, `[Range]` and `[RequireComponent]` where useful.
- One class per file; the file name matches the class name.
- Namespaces: `StillCursed.Player`, `StillCursed.Enemies`, `StillCursed.UI`, …
- Explicit access modifiers. Allman braces. No magic numbers. Short methods with one job each. Comments explain *why*.

## Unity patterns
- Cache components in `Awake`. Never call `GetComponent`, `Find` or `FindObjectsByType` in `Update`.
- Subscribe to events and input in `OnEnable`, unsubscribe in `OnDisable`. Put Rigidbody physics in `FixedUpdate` (`CharacterController` movement runs in `Update`).
- Keep input reading separate from gameplay logic.
- Decouple with C# events (`event Action<T>`) and interfaces. Use `UnityEvent` only for Inspector wiring.
- ScriptableObjects for data (weapons, abilities, enemy stats).
- Enum-based state machines for player and enemy AI; split into one class per state when they grow.
- `UnityEngine.Pool.ObjectPool<T>` for projectiles, VFX and blood decals.
- No allocations or LINQ in `Update`. Use `CompareTag`. Use non-alloc physics queries.
- Avoid: singletons everywhere, `SendMessage`, string lookups, `Resources.Load`, God-MonoBehaviours.

## Working in this repo
- **Only edit `.cs` files (and docs) unless asked.** Don't hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files.
- Never touch `Library/`, `Temp/`, `Logs/`, `obj/` or `UserSettings/`.
- When moving or renaming a script, move its `.meta` file with it, or tell Bertram to do it in the Unity editor so references don't break.
- You can't press Play. After a change, list exactly what Bertram must do in the editor (add component, assign fields, set up Input Actions) and what to test.
- Compile errors: ask Bertram for the Console output, or read the Editor log (`%LOCALAPPDATA%\Unity\Editor\Editor.log`).
- For any feature bigger than a small fix: **plan first, then wait for approval** before writing code.
- Work in small vertical slices. Suggest a git commit after each working step.

## AI Policy (important)
**AI helps make the game; people make what players experience.**
- 🟢 Fine: code (gameplay, AI, UI, shaders, tools, tests), math and balancing, critique, research, organizing docs.
- 🔴 Never: art or sprites, music, SFX, voice, dialogue, quest and item text, lore, names, translations, or AI-generated content at runtime. Don't create image, audio or text assets for the game.
- 🟡 Placeholders: only gray boxes or text clearly marked `PLACEHOLDER`, listed so they're replaced before release.
- If a request moves toward player-facing content, start the reply with **⚠️ AI Policy**, name the rule, and offer the behind-the-scenes alternative (structure, questions, critique, a code hook for Bertram's own content).

## How to explain (important)
After each code change, give a **brief** explanation of 3–6 bullets:
1. What it does, in one line.
2. Why it's built this way (the pattern behind it).
3. One new concept, named and explained in a sentence or two.
4. How to hook it up in Unity.
5. Optionally, one thing to try or tweak.
Learning notes, not a lecture. When reviewing Bertram's own code, be honest: say what's good, then what to change and why.

## Game design essentials
Full design docs are in Bertram's Google Drive (GameDev > Still Cursed). Ask before inventing design.
- **Scope creep is the enemy.** Stick to core mechanics.
- **Feel first:** responsive movement and very impactful attacks, with strong feedback (hit-stop, screen shake, sound, particles). It's fine to cheat to make it fun.
- **Controls** (keyboard + mouse / gamepad):
  - Movement and stance: WASD / left stick move · C / East crouch (toggle) · Left Shift / South dash (later also vault). No sprint for now.
  - Interact: F / West.
  - Ranged: hold RMB to aim and LMB to fire / push the right stick to aim and Right Shoulder to fire. Planned later: aiming zooms toward the aim point and makes the shot stronger.
  - Camera: Q and E rotate, R top-down, scroll zoom / D-pad.
  - Planned: melee on the attack button (depends on the weapon), 1/2 and Alt to switch weapons, Tab for **Ether** mode (slows time almost to zero, "True Sight" silver post-process, target Ether abilities; gamepad button not decided).
- **Systems:**
  - Stealth: vision cones (shown during True Sight) and visible detection indicators; hiding spots (bushes, tall grass, curtains, low cover); distractions (lights, sounds).
  - Enemies: patrol paths, alerting others, taking cover, using the same interactables as the player.
  - Weapons are separate objects on the character; large weapons follow the aim. The main weapon is the sword **Shadowsong**.
  - Ether is mana with slots and tiers.
- **Technical notes:** Ether slow-motion must not break UI or audio (use unscaled time where needed). Lighting matters for stealth (URP lights). Blood decals are pooled.

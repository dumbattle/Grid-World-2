# Open design decisions

Design decisions we haven't made yet, in the order we plan to tackle them. The leans are starting points, not decisions. When one is decided, record it in the relevant rule or system doc and remove it from this list.

Settled design is in [architecture.md](../.claude/rules/architecture.md).

## Can wait until the features need them

| Decision | The question | Current lean |
|---|---|---|
| **Flags and conditions** | How do story flags work, and how do NPCs and triggers change based on them, including single-use triggers? | Settled and built in the [progression milestone](plans/progression.md): progress keys that never decrease, load conditions checked when an area loads, and talk variants chosen at talk time |
| **Saving** | What's saved, in what format, how is it versioned, and when can the player save? Running cutscenes hold live sequences that can't easily be saved. | A plain data format with a version number from day one. Saving probably waits until no cutscene is running |
| **Audio** | How do music changes work across areas, and do tracks crossfade? | Per-area music, with a crossfade at borders since there's no screen transition to hide a change |
| **Reuse** | How do other games consume the framework: a Unity package, a copy, or a shared folder like LPE? | Follow how LPE is shared, unless that's been a problem |

## Checks and open items from settled design

- Measure the hitch when a large area scene activates.
- Confirm cached contexts can support a game context's second state reference. If they can't, the game's context needs its own small cache.
- Prove the game extension pattern with a small test in `Game`.
- Check how tile data authoring fits with LPE's rule tiles and tile metadata tools.
- Test tall grass as an overlay tile on the `Entity On Ground` layer once real tiles exist.
- Test `[SerializeReference]` feature records at scale. A bulky feature can store its data as arrays in one record.
- Measure the memory cost of always-loaded assets, since area data assets keep everything they reference in memory, including NPC sprites.
- Check in play: the idle frame on a follower that waits a tick at the start of a chain, and the one-tick delay before a ledge hop.
- The camera sets only its height from the view size, so a wide Game view shows more tiles across than the activation margins assume. Touching areas are always loaded, so this matters only for areas that don't touch. A fix would letterbox or pillarbox the camera to the view size.
- Consider `AllAiInChunk(...)` as an optional helper if spawning sprites ends up building a per-area entity list.
- Other stuck cutscene cases: watch for them and raise them when they come up.
- An NPC belongs to the area it was baked in, so one that walks into a neighbouring area vanishes when its home area unloads, even if the player can see it. Shipped AIs keep NPCs inside their own area, so only a cutscene can cause this today. Revisit if it shows up in play.

## Not built yet

Settled in the rules, but not in the code after the first slice.

- **Feature lifecycle:** unload holds (`b.HoldUnloads()`), built when a cutscene first needs its areas kept. Until then, an AI's pause-when-inactive option only matters for the one tick between an area deactivating and unloading; revisit it once holds exist. See the [plan](plans/feature-lifecycle.md#later-not-in-this-milestone).
- **Cutscenes:** skippable cutscenes, using the same fast forward as removals.
- **Features:** `returnToRoute`, `Walk(id, tile)`, props, ledges, pathfinding, saving, and game extension.
- **Authoring:** an Inspector button on `PatrolAIBehaviour` that changes where the NPC starts in its cycle, by rotating the points and moving the NPC onto the new first point.
- **Hooks:** `failedMoves`.
- **Rendering:** pixel snapping, a separate run clip (running plays the walk at double speed), the step visual style asset, and footstep sounds from the `step` frame tag. A turn mid-chain restarts the walk cycle; keeping the frame needs a start frame on LPE's `AnimationPlayer.Set`.
- **World data:** the override tilemap, and the "Go to area" window.
- **Doors and triggers:** triggers that NPCs fire, and leaving an interior by walking into its edge, which needs `failedMoves`.
- **Input:** pausing. Only the interact press is buffered so far.
- **Camera:** the look-at controller, camera effects, and cutscene camera locks.
- **Saving:** only the shape is settled: `Save(writer, detailed)` on loaded features, with records keyed by typed feature ID, generated IDs restored by their parent, and the generated ID counter saved.
- **Tooling:** a capability leak review, alongside `/capability-review`'s naming review. It would look for state reached without a permission: `Read` functions that return mutable state, `internal` or public members on state, casts of contexts, and helpers constrained only on `IWorldFunctionContext` that touch state.

## Unchecked

- **Bake All and the pre-build bake** haven't been run. Unity may refuse to open scenes during a build.
- **Bake on save** has only run in batch mode, through Create Test World.
- **Large area stress test:** area sizes are constants in `CreateTestWorld`, so it's easy to try.

## Editor tasks

- Rename `Assets/Scenes/` to `1. Scenes` in the Editor, because the build settings point to it.

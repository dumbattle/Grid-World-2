# Triggers

Tiles that start a cutscene when the player finishes a step onto them. [Doors](doors.md) are built on them. The design rules are in [architecture.md](../.claude/rules/architecture.md#triggers-props-and-interaction). Cutscenes themselves are in [cutscenes.md](cutscenes.md).

Code: `GridWorld/Triggers/`, `Movement/StepCompleted.cs`, `Functions/StepCompletedFunctions.cs`, `Functions/TriggerFunctions.cs`.

## The `stepsCompleted` hook

`world.stepsCompleted` lists the steps that finished last tick, as `StepCompleted` records: the entity, the tile it came from, and the tile it landed on.

- `MovementSystem` clears it at the start of each movement phase, after the cutscene phase has read it.
- It records a step on the tick the step shows as finished, as it advances. A one-tick step finishes on the tick it starts, and is recorded then, in tie-break order.
- Turns, teleports, and blocked moves record nothing.

Reading takes ReadStepsCompleted (`GetStepsCompleted`). Recording and clearing (`RecordStepIfFinished`, `ClearStepsCompleted`) take ResolveMovement, since only movement writes the queue. A game can read it for its own mechanics.

## Triggers

`world.triggers` is a `WorldTriggers`: a `tile2trigger` map, with one cutscene per tile. A tile can have a trigger and an interaction at once; they're kept apart.

| Function | Permission | What it does |
|---|---|---|
| `TryAddTriggers(worldTiles, cutscene, out clash)` | InitializeWorld | Adds the cutscene to every tile in the rectangle. If any tile already has one, it adds nothing and returns false with that tile in `clash`. A null cutscene or an empty rectangle throws |
| `TryGetTriggerAt(tile, out cutscene)` | ReadTriggers | The trigger on a tile, if any |

There are no remove functions yet.

## `TriggerSystem`

Runs in the cutscene phase with a `TriggerContext` (ReadStepsCompleted, ReadTriggers, ReadEntities, QueryEntities, RequestCutscenes), after `InteractionSystem` and before `CutsceneSystem`, so a trigger's cutscene starts on the tick after the step finished. That's before the decision phase, so its locks stop the player on the trigger tile even with a direction held.

For each step the player finished last tick, it requests the trigger on the tile it landed on.

- A locked player never fires triggers, so a cutscene can walk the player across them.
- Only the player fires triggers. NPCs don't.
- Standing on a trigger doesn't fire it again. Each landing fires it once, so walking along a row of trigger tiles fires on each.
- If the cutscene can't start, such as when one of its entities is locked, `CutsceneSystem` drops it with a log, and the trigger fires again on the next landing.

## Authoring

**Trigger** (`TriggerBehaviour`): a world feature with an optional ID, a `size` in tiles from its own tile upward and rightward, and a cutscene chosen with the [cutscene picker](interaction.md#authoring). It draws as an orange rectangle. A size below 1 or a missing cutscene is a bake error, and the bake stores a copy of the cutscene.

At startup, `TriggerFeatureType` checks the cutscene, the size, and the area bounds, then adds every tile at once. A clash is an error naming the area and the area-local tile.

## Test content

In `TEST_a`, made by Create Test World: **`TEST_a_dance_trigger`**, a trigger three tiles below the player spawn, at (5,2). Its `TestDanceCutscene` spins the player twice. Walk down onto it.

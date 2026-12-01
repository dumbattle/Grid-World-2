# Plan: doors and interiors milestone

The player walks onto a door tile, the screen fades to black, the player appears inside an interior, and the screen fades back in once it has loaded. Stepping onto a mat inside takes them back out. Generic triggers, tiles that start a cutscene when the player steps on them, come first, since doors are built on them.

Status: done. Slice 1 is documented in [triggers](../triggers.md), and slice 2 in [doors](../doors.md), [the screen fade](../cutscenes.md#the-screen-fade), and [interiors](../authoring-areas.md#interiors).

## Slice 1: the `stepsCompleted` hook and triggers

- `MovementSystem` writes a `StepCompleted` (entity, from, to) to `world.stepsCompleted` on the tick a step shows as finished, and clears the queue at the start of each movement phase.
- `TriggerBehaviour` is a world feature with an optional ID, a size, and a cutscene. `TriggerFeatureType` adds it to `world.triggers`, one per tile, with a startup error naming the area for a clash or a tile outside the bounds.
- `TriggerSystem` runs in the cutscene phase before `CutsceneSystem`. For each step the player finished last tick onto a trigger tile, it requests the cutscene, unless the player is locked.
- Only the player fires triggers.
- Test content: `TEST_a_dance_trigger`, three tiles below the spawn.

## Slice 2: interiors, the fade, and doors

- **Interior offsets:** an **Interior** checkbox on `AreaBehaviour`. Interiors are authored at (0,0). Every bake recomputes every interior's offset: a row below the outdoor areas, sorted by area ID, with a gap wider than the view plus the deactivate margin.
- **Loader:** `AreaSceneLoader` shifts an interior scene's root objects by its offset when it loads, and when it's already open at Play. A scene that fails to load is marked failed.
- **Fade:** `PlayFade` sets the target on `world.screenFade`, a `ScreenFadeState`. A cutscene that fades holds the fade, and another that fades is dropped while it's held. The fade covers the text box too. `ScreenFadeBehaviour`, a full-screen UI Toolkit element, advances it once per tick from the root and marks it finished. Fading in waits until every active area's scene has loaded or failed. With no fade behaviour, a fade finishes at once with a warning. Length is an Inspector field, 16 ticks by default.
- **Doors:** `DoorBehaviour` is a world feature with an ID, a size, a destination area ID, a local tile, and a facing. `DoorFeatureType` checks the destination at startup and adds a `DoorCutscene` to the triggers: fade out, teleport and face, fade in. New builder steps `b.FadeOut()` and `b.FadeIn()`, and `TryGetWorldTile(areaId, localTile)` under ReadAreas, which `CutsceneBuildContext` gains.
- **Test content:** a `TEST_house` interior with a door from `TEST_a` and a mat back out, and a `TEST_ScreenFade` in `TEST_Main`.

## Decided

- A door is its own feature rather than a trigger with `DoorCutscene` picked, so its destination is checked at startup.
- Interiors are exited by stepping onto a mat. Walking into the edge needs the `failedMoves` hook.
- The fade-in waits for all active areas.
- Interior offsets are set at bake time.

## Later, not in this milestone

- triggers that NPCs can fire
- leaving an interior by walking into its edge, with the `failedMoves` hook

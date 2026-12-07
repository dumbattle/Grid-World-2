# Doors

Tiles that take the player to another area: the screen fades out, the player appears at the destination, and the screen fades back in once that area has loaded. Doors are built on [triggers](triggers.md), and use [the screen fade](cutscenes.md#the-screen-fade). Interiors and their offsets are in [World and areas](world-and-areas.md#interiors-and-offsets).

Code: `GridWorld/Doors/`.

## `DoorCutscene`

A serializable `ICutscene` with a destination area ID, a local tile in that area, and an arrival facing (down by default). Its build converts the tile with `TryGetWorldTile`, then:

1. `FadeOut()`
2. `Teleport(player, worldTile)`
3. `Face(player, facing)`
4. `FadeIn()`

An unknown area, a tile outside it, or no facing throws, so the cutscene is dropped with an error. Because it's serializable, the cutscene picker also offers it on plain triggers and interact tiles, without the load check below.

The destination is stored as an area ID and a local tile, never a world tile, because interior offsets change when interiors are added.

## Authoring

**Door** (`DoorBehaviour`): a world feature with an ID, a `size` in tiles from its own tile upward and rightward, a destination area ID, a destination tile local to that area, and an arrival facing. It draws as a green rectangle.

| Problem | Result |
|---|---|
| Size below 1, no destination area, or no arrival facing | Bake error |
| The destination area isn't in the world data yet | Bake warning. It's normal when the destination hasn't been baked |

Loading a record, `DoorFeatureType` checks the size, the area bounds, the facing, and that the destination tile is in an area, then adds a `DoorCutscene` to every tile through `TryAddTriggers`. A door shares the trigger map, so a door and a trigger on the same tile is an error naming the area and the tile. Every problem is a load error naming the area. It returns a `TriggerFeature`, as a trigger does, so unloading the door removes its tiles.

A door fires as a trigger does: when the player, unlocked, finishes a step onto it. To leave an interior, put a door on a mat tile inside its entrance, and arrive one tile in from it, so the player doesn't land on a door.

## Test content

Made by Create Test World:

- **`TEST_a_house_door`** at (20,8), the gap in the bottom of a walled house in `TEST_a` from (19,8) to (21,10). Walk up into it from (20,7). It leads to `TEST_house` (5,1), facing up.
- **`TEST_house`**, a 10×8 interior in `TEST_Area_house`, floored with `TEST_Floor` and walled all round.
- **`TEST_house_exit`**, the mat at (5,0), a gap in the house's bottom wall. Step down onto it to return to (20,7) in `TEST_a`, facing down.

While you're inside, `TEST_a`, `TEST_b` and `TEST_c` unload, scenes and features both. Leaving, the fade-in waits until their scenes have loaded and their features have loaded, and their NPCs are back on their baked tiles.

The fade-in waits on `AreActiveAreasReady`, which checks both each active area's scene and its loaded flag, so the player never sees an area without its art or its NPCs. If an NPC's baked tile is where the player arrives, the NPC loads beside them instead.

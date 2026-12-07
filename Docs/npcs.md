# NPCs and AI

How NPCs are placed, baked, and moved by their AI, and how spawn zones keep mobs alive. The design rules are in [architecture.md](../.claude/rules/architecture.md#npc-ai).

Code: `GridWorld/NPCs/` (authoring and baked records), `GridWorld/AI/` (runtime AI), and `GridWorld/Spawning/` (spawn zones).

## Placing an NPC

1. Add an object to an area scene, on the tile where the NPC starts, and give it an `NpcBehaviour` with an ID, an entity definition, and a facing. See [Feature IDs](authoring-areas.md#feature-ids).
2. Optionally, add one AI profile to the same object: `SpinAIBehaviour`, `WanderAIBehaviour`, or `PatrolAIBehaviour`. An NPC with none stands still.
3. Save the scene to bake it.

Every profile has **Pause When Area Inactive**, on by default. Waits are in ticks, at 60 a second.

| Profile | Settings | Behaviour |
|---|---|---|
| Spin | Min and max wait | Stays on its tile, and turns to a random new direction after each wait |
| Wander | Region Space, region, and min and max wait | After each wait, steps once onto a random free tile it can enter inside the region. With none free, it waits again |
| Patrol | Points (tile offset, facing, wait), and Loop or Ping Pong | Walks to each point in turn. On arrival it turns to the point's facing, if set, then waits. Loop goes from the last point back to the first; Ping Pong walks the route in reverse |

### Relative and area tiles

Moving an NPC should usually move its route or region with it, so AI tiles can be offsets from the NPC's tile:

- **Patrol points are always offsets.** (0,0) is the NPC's own tile, and (0,3) is 3 tiles above it. Moving the NPC moves the whole route.
- **A wander region has a Region Space dropdown.**
  - **Relative to NPC** stores the region as an offset, so it moves with the NPC. New components start this way, with a 5×5 region around the NPC.
  - **Area tiles** stores area-local tiles, so the region stays put and you can move the NPC's start tile inside it. Components saved before the setting existed load this way.
  - Changing the dropdown converts the numbers so the region stays where it is in the scene. Undo works, and so does changing several objects at once.

The bake converts everything to area-local tiles, so the baked data and runtime don't depend on the space. The Inspector and gizmos take the NPC's tile from its position rounded down, which matches the bake for an area grid at the origin with one-unit cells.

Patrol details:

- Consecutive points must share a row or column, including last to first for Loop. Two points on one tile turn the NPC in place.
- The NPC starts heading for point 0, so it must share a row or column with it: one of point 0's offset values must be 0.
- A blocked step retries every tick until the way is clear.
- An NPC out of line with its next point, which can only happen at runtime, stands still and logs one warning. There's no `returnToRoute` yet, because it needs pathfinding.

The NPC and its profile draw gizmos: a cyan square with a facing line, the wander region, and the patrol route when selected.

## Bake

`NpcBehaviour.BakeRecord` returns one `NpcData` record: ID, definition, local tile, facing, and a `[SerializeReference]` list of add-on records. Each `NpcAddonBehaviour` on the object adds its own record through `Bake(baker, localTile)`, which returns null after logging an error. Wander and patrol convert their tiles to area-local tiles from `localTile` before checking them. Errors show the area-local values, plus the relative values you set where that helps.

| Problem | Result |
|---|---|
| No definition or no facing | Error, no record |
| More than one AI profile | Error, no record |
| Wander region empty, or not containing the NPC | Error, no record |
| Wander or spin max wait below min | Error, no record |
| Patrol with fewer than two points, or points not in line | Error, no record |
| NPC not in line with patrol point 0 | Error, no record |

## Loading

`NpcFeatureType` is one of the built-in feature types. Loading a record checks the NPC's own placement, spawns the entity at the world tile as a `LoadedEntity` feature under the area's `LoadedArea`, then calls `Load(ctx, area, id, npc)` on each add-on, in order, and returns the feature. Placement is checked before the spawn. Each add-on checks its own data before adding anything, but an add-on that throws leaves the NPC and the add-ons before it loaded, so the [load check](authoring-areas.md#the-load-check) is what finds bad data before play. Messages name the area, the NPC's ID if it has one, and its area-local tile. Unloading the NPC despawns it, which removes every add-on's components.

| Problem | Result |
|---|---|
| No definition or no facing | Throws |
| NPC's tile outside the area's bounds | Throws |
| NPC's tile already holds another of this area's features | Throws |
| NPC's tile holds anything else as the area loads, such as the player or a neighbouring area's NPC | Logs, and the NPC loads on the nearest free tile, searching as a teleport does. Throws if there's none in range |
| An add-on whose class went missing after the bake | Throws |
| Wander region not inside the area's bounds | Throws |
| A patrol point outside the area's bounds | Throws, giving the point's number |
| NPC's tile can't be entered from any direction | Warning, and the NPC still spawns |
| A patrol point can't be entered from any direction | Warning, and the NPC still spawns |

A behaviour's bake can't catch these, because it doesn't compare features with tile data or with each other, but the bake's load check reports them. In play, a throw is caught as the area loads and logged as an error, and the rest of the area still loads. The wander and patrol rows come from `WanderAIData` and `PatrolAIData`, which override `NpcAIData.Check`. The default does nothing, and `npc` is the description that starts each message.

AI add-ons derive from `NpcAIData`. Its `Load` calls `Check(ctx, area, npc)`, then `CreateAI(area)` for a fresh `EntityAI`, sets `pausesWhenInactive`, and adds it with `AddAI`. Building a new AI per NPC keeps runtime state out of baked data. An entity can have only one AI, and a second `AddAI` throws.

## Runtime

`AISystem` runs in the decision phase, after `PlayerInputSystem`, with an `AIContext` (read tiles, entities, and areas; request moves; use random). For each entity with an `ai` component, it calls `Decide(ctx, self)` unless:

- the entity is partway through a step,
- a cutscene has it locked, or
- its area is inactive and its AI pauses when inactive. An entity outside every area counts as inactive. Since an inactive area unloads on the next tick, this only matters for the tick between, and later during unload holds.

An entity that has just finished a step still decides, so a patrol walks consecutive steps without a gap. AI only submits move requests; movement resolves them like the player's, so an NPC can't walk into the player or another NPC.

Randomness comes from `WorldInstance.random`, a `System.Random` seeded at startup from **Random Seed** on `WorldSettingsSO`. The same seed and inputs give the same run.

### Feature IDs at runtime

Each NPC is a `LoadedEntity` feature under its area's `LoadedArea`, spawned with its typed ID, or a generated one such as `TEST_a#4` if it has none. A cutscene finds an NPC by its typed ID with `TryGetEntity(featureId, out id)`, under QueryEntities, ignoring case. Once the NPC is removed, `TryGetEntity` returns false.

`RequestUnloadFeature(featureId)` or `RequestRemoveEntity(id)` removes an NPC in the next tick's despawn phase. See [Features and unloading](world-and-areas.md#features-and-unloading).

## Adding an AI profile

1. An `EntityAI` subclass with its runtime state, whose `Decide(ctx, self)` calls `ctx.RequestMove`.
2. A `[Serializable]` record deriving from `NpcAIData`, holding area-local settings, whose `CreateAI(area)` builds the AI with world tiles.
3. An `NpcAIBehaviour` subclass whose `Bake(baker, localTile)` checks its settings and returns the record.

Other add-ons, such as the Interact add-on (`NpcInteractBehaviour`, described in [Interaction](interaction.md#authoring)) and the Talk add-on (`NpcTalkBehaviour`, described in [Dialogue](dialogue.md#talking-npcs)), derive from `NpcAddonBehaviour` and `NpcAddonData` instead, and check their data and add their own components in `Load`. An AI add-on that needs checks against tile data overrides `Check`. `SpinAIBehaviour`, `SpinAIData`, and `SpinAI` are the simplest example.

## Spawn zones

A spawn zone keeps up to a set number of mobs alive inside a rectangle while its area is active. Mobs are spawned at runtime, not baked. A zone is a feature under its area, and the parent of its mobs, so removing a mob with `RequestRemoveEntity` goes through the zone. When its area unloads, the zone unloads its mobs and stops ticking. When the area loads again, the zone starts afresh, with no mobs and its delay restarted.

### Placing a zone

1. Add an object to an area scene and give it a `SpawnZoneBehaviour`: an ID, a Region Space, a region, an entity definition, **Max Count** (3), and **Respawn Delay Ticks** (300). The region draws as an orange rectangle.
   - Region Space works like a wander region's, but **Relative to zone** measures from the zone object's tile. New zones start relative, with a 5×5 region around the object.
   - With **Area tiles**, the region stays put when you move the object.
2. Optionally, add one mob AI profile to the same object: `SpawnWanderAIBehaviour` or `SpawnSpinAIBehaviour`. Mobs with none stand still. Each has min and max waits and **Pause When Area Inactive**, as for NPCs. Wandering mobs wander inside the zone's region.
3. Save the scene to bake it.

| Problem | Result |
|---|---|
| Empty region, no definition, max count below 1, or a negative delay | Bake error, no record |
| More than one mob AI profile | Bake error, no record |
| Wait max below min | Bake error, no record |
| Region not inside the area's bounds | Throws when the area loads, naming the area |
| No definition, or the AI's class went missing after the bake | Throws when the area loads, naming the area |

### Runtime

The bake writes a `SpawnZoneData` record. Loading it, `SpawnZoneFeatureType<SpawnZoneData>` checks it and calls its `CreateZone(area)`, which builds a `SpawnZone` with its region in world tiles. It adds the zone as a feature under its area, with its typed ID or a generated one, then to `WorldInstance.spawnZones`.

Each mob is a `LoadedEntity` feature under its zone, with a generated ID that starts with the zone's ID, such as `TEST_b_slime_zone#7`. When a mob is unloaded, the zone despawns it, drops it from its list, and calls `OnRemoved`, which restarts the delay. Unloading the zone unloads its mobs first, then removes it from `spawnZones`.

`SpawnSystem` runs in the spawn phase, after the despawn phase, and calls `Tick` on each zone in order with a `FeatureLoadContext`. A zone's tick:

1. Stops if the zone is inactive. By default that's when the area holding the region's corner is inactive, so the delay doesn't count down while you're away.
2. Counts the delay down, and once it reaches 0 with fewer than **Max Count** mobs, spawns one and restarts the delay.

Zones start empty, so a zone with a 180-tick delay fills one mob every 3 seconds. A spawn picks a random tile in the region with no entity on it that can be entered from some direction, preferring tiles outside the view so mobs don't appear on screen. If every free tile is in view, it uses one anyway, and if none is free it tries again next tick. Each mob gets a random facing and its own new AI. Randomness comes from `WorldInstance.random`, so the same seed gives the same spawns.

### Extending zones

Each step is a protected virtual method on `SpawnZone`: `IsActive`, `ShouldSpawn`, `TrySpawn`, `TryChooseTile`, `CanSpawnOn`, `ChooseDefinition`, `ChooseFacing`, `CreateAI`, `OnSpawned`, and `OnRemoved`. `Tick` itself is virtual too. Call the base `OnSpawned` when overriding it, because it tracks the mob.

To use a subclass:

1. Subclass `SpawnZone` and override the steps you need.
2. Subclass `SpawnZoneData` with any extra settings, overriding `CreateZone(area)` to return your zone. `ToWorldRegion(area)` converts the region.
3. Subclass `SpawnZoneBehaviour`, overriding `Validate(baker)` and `CreateRecord(localRegion, ai)` to bake your data. The base bake copies the zone's ID onto the record. `CreateRecord` receives the region already converted to area-local tiles. Its settings are readable through protected getters, including `authoredRegion` and `regionTileSpace` for the region as set in the Inspector.
4. Register a `SpawnZoneFeatureType<YourData>` in your `WorldFeatureTypesSO` subclass. See [Adding a world feature type](authoring-areas.md#adding-a-world-feature-type).

A new mob AI profile is a `SpawnAIData` record whose `Create(zoneRegion)` builds the `EntityAI`, plus a `SpawnAIBehaviour` whose `Bake(baker)` returns it. `SpawnSpinAIData` and `SpawnSpinAIBehaviour` are the simplest example.

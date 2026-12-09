# World state and areas

How world state is held, how systems reach it, how the world starts up, and how area scenes stream. The design rules are in [architecture.md](../.claude/rules/architecture.md#state-and-contexts).

Code: `GridWorld/WorldInstance.cs`, `Contexts/`, `Permissions/`, `Functions/`, `World/`, `Areas/`.

## `WorldInstance`

Owns all overworld state as public fields. Only the root holds it.

| Field | What it is | Written by |
|---|---|---|
| `entityIds`, `components` | Entity IDs and component stores (`tile`, `facing`, `definition`, `step`, `ai`, `featureId`, `dialogue`, and the `scripted` lock) | Startup, spawn phase, cutscene phase, movement |
| `spawnZones` | Every `SpawnZone`, in the order they were added | Loading and unloading spawn zones |
| `viewTiles` | The view size in tiles, from the world settings (15×11 by default) | Startup |
| `random` | A `System.Random`, seeded at startup from the world settings | Startup, decision phase |
| `player` | The player's `EntityID` | The player spawn's load |
| `tiles`, `occupancy` | Tile data lookup and `tile2entity` | Startup, movement |
| `areas` | Each area's ID, world bounds, offset, active flag, and loaded flag | Startup, area activation, the feature lifecycle |
| `input` | Held directions and run, as Unity last reported them | Root, each frame |
| `cameraController` | The current `ICameraController` | Root |
| `playerControl` | The player's hold timer | Decision phase |
| `id2moveRequest` | Move requests, Decision → Movement. Cutscenes write them too | Cutscene and decision phases |
| `runningCutscenes` | Each running cutscene, in start order | Cutscene phase |
| `dialogue` | The `DialogueRequest` showing, or null. See [Dialogue](dialogue.md) | Cutscene phase, and the text box between ticks |
| `screenFade` | A `ScreenFadeState`: the fade's target, whether it's reached, and the cutscene holding it. See [Cutscenes](cutscenes.md#the-screen-fade) | Cutscene phase, and the fade UI between ticks |
| `cutsceneRequests` | Queued `ICutscene`s to build and start, Anyone → Cutscene | Anything with RequestCutscenes |
| `interactions` | A `WorldInteractions`: the entity interaction store and the `tile2interaction` map. See [Interaction](interaction.md) | Loading and unloading features, and despawns |
| `interactAttempts` | The player's interact attempts, Decision → next tick's Cutscene | Decision phase |
| `stepsCompleted` | Steps that finished, Movement → next tick's Cutscene. See [Triggers](triggers.md#the-stepscompleted-hook) | Movement phase |
| `triggers` | A `WorldTriggers`: the `tile2trigger` map. See [Triggers](triggers.md) | Loading and unloading features |
| `featureId2feature` | Every loaded feature by feature ID, ignoring case. See [Features and unloading](#features-and-unloading) | Startup, spawn phase, despawn phase |
| `areaId2loadedArea`, `globalParent` | Each area's `LoadedArea`, holding its data asset, and the `GlobalFeatureParent` | Startup |
| `nextGeneratedFeatureId` | The counter behind generated feature IDs | Startup, spawn phase |
| `unloadRequests` | Feature IDs to unload, Anyone → next tick's Despawn | Anything with RequestUnloads |
| `progress` | A `WorldProgress`: every progress value by key ID, ignoring case. See [Progress](#progress) | Cutscene phase |

## Contexts and permissions

A system gets a context from `world.GetContext<T>()`, which creates it once and caches it by type. A context has no state of its own: it's a list of `IPerm_*` markers.

| Context | Permissions | Used by |
|---|---|---|
| `WorldSetupContext` | InitializeWorld | Startup: areas, the random seed, and the view size |
| `FeatureLoadContext` | ReadTileAccess, ReadEntities, QueryEntities, QueryFeatures, ReadAreas, ReadCamera, SpawnEntities, QuerySpawnZones, ReadProgress, LoadFeatures | Feature types' `Load`, `SpawnSystem`, and every `SpawnZone` |
| `FeatureUnloadContext` | ReadEntities, QueryFeatures, UnloadFeatures, DespawnEntities | Every parent's `TryUnloadChild` and every feature's `Unload` |
| `AreaLoadingContext` | ReadAreas, QueryAreas, QueryFeatures, MarkAreasLoaded, ManageLoads | `FeatureLifecycleSystem` in the spawn phase. It hands out `FeatureLoadContext` |
| `AreaUnloadingContext` | ReadAreas, QueryAreas, QueryFeatures, MarkAreasUnloaded, ManageUnloads | `FeatureLifecycleSystem` in the despawn phase. It hands out `FeatureUnloadContext` |
| `DecisionPhaseContext` | ReadEntities, QueryEntities, RequestMove, ManagePlayerInput, WriteInteractAttempts, ClearInteractAttempts | `PlayerInputSystem` |
| `InteractionContext` | ReadInteractAttempts, ReadInteractions, RequestCutscenes | `InteractionSystem` |
| `TriggerContext` | ReadStepsCompleted, ReadTriggers, ReadEntities, QueryEntities, RequestCutscenes | `TriggerSystem` |
| `AIContext` | ReadTileAccess, ReadEntities, QueryEntities, ReadAreas, RequestMove | `AISystem` and every `EntityAI` |
| `CutsceneSystemContext` | ReadEntities, ManageCutscenes | `CutsceneSystem`. It hands out the other two cutscene contexts |
| `CutsceneContext` | ReadEntities, RequestMove, Teleport, PlayDialogue, PlayFade, RequestUnloads, AdvanceProgress | `CutsceneBuilder` and every cutscene step |
| `CutsceneBuildContext` | ReadEntityDefinitions, ReadEntities, QueryEntities, ReadAreas, ReadProgress | `ICutscene.Build` and `Extend` functions |
| `MovementPhaseContext` | ReadTileAccess, ReadEntities, QueryEntities, ReadEntityDefinitions, ResolveMovement | `MovementSystem` |
| `AreaActivationContext` | ReadAreas, QueryAreas, UpdateAreas | `AreaActivationSystem` |
| `DialogueUIContext` | DialogueUI | `DialogueBox`, and the root when it has no box |
| `ScreenFadeUIContext` | FadeUI | `ScreenFadeBehaviour`, and the root when it has no fade |
| `RenderContext` | ReadEntities, QueryEntities, ReadEntityDefinitions, ReadAreas, QueryAreas, Rendering | `WorldView`, `CameraView`, camera controllers, `AreaSceneLoader` |

Functions are extension methods in `Functions/` (and next to their system, such as `Areas/AreaFunctions.cs`), constrained on `IWorldFunctionContext` plus one marker (or none, for helpers with no gameplay effect such as `RandomRange`). Read permissions return data about something the caller passes in, and Query permissions return entities or areas the caller didn't have: `TryGetTile(id, out tile)` is under ReadEntities, while `GetPlayer`, `TryGetEntity`, `CollectEntities` and `GetEntityAt` are under QueryEntities. A read keyed by an entity ID is a `TryGet` that returns false once the entity is gone, so callers handle a removed entity rather than throwing. Rendering, ManageCutscenes and the two UI permissions are broad, each held by one context only. The naming rules are in [naming-rules.md](../.claude/skills/capability-review/naming-rules.md), and `/capability-review` checks names against them:

```csharp
public static bool TryGetTile<T>(this T ctx, EntityID id, out Vector2Int tile)
            where T : IWorldFunctionContext, IPerm_ReadEntities {
    return ctx.data.components.tile.TryGet(id, out tile);
}
```

To add an operation, write a function like this. To give a system new access, add an `IPerm_*` marker (one file each in `Permissions/`) and list it on that system's context. Only functions touch `ctx.data`; systems never cast a context to `IWorldFunctionContext`.

## Spawning and despawning

Entities are created with `SpawnEntity` and `AddAI` in `SpawnFunctions`, under SpawnEntities. `FeatureLoadContext` holds that permission, so loading a record and a spawn zone's tick spawn the same way.

- `SpawnEntity(parent, featureId, definition, tile, facing)` creates the entity and the `LoadedEntity` feature it belongs to, under `parent`, and returns the feature. A null `featureId` generates one; an overload without it always does. It gives the entity `tile`, `facing`, `definition`, `step`, and `featureId` components. It checks the definition, facing, and that the tile is free before adding anything, and throws on a feature ID already taken.
- `AddAI` throws if the entity already has one.

Nothing removes an entity directly. Anything with RequestUnloads posts a request, and the entity's feature despawns it as it unloads. See [Features and unloading](#features-and-unloading).

`Despawn(id)`, under DespawnEntities, is what a `LoadedEntity` calls when it unloads. Only `FeatureUnloadContext` holds that permission.

- It releases the entity's tile. Mid-step, that's the target tile, since the old one was released when the step began.
- It removes the entity from every component store and drops any pending move request.
- Its `EntityID` is never reused. `EntityExists(id)`, under ReadEntities, returns false from then on, and every `TryGet` read returns false.
- It throws if the entity doesn't exist, or is the player.

Every store derives from `EntityComponentStore`, and the manager keeps a list of them for this. The framework's stores are added in its constructor. A game adds its own with `components.AddStore(store)` when it creates them, so despawning cleans them up too. Adding a store twice throws.

`EntityIDManager.count` is the number of IDs ever created, and `liveCount` the number that still exist.

## Features and unloading

A feature is anything in the world that loads and unloads, such as an NPC, a trigger, or a spawn zone. Code: `GridWorld/Lifecycle/`, `Functions/FeatureFunctions.cs`. Every baked record loads as a feature, and unloading it removes exactly what it added. Features load and unload with their areas: see [Loading with the areas](#loading-with-the-areas).

- **`LoadedFeature`** has a `featureId`, a `parent`, and `isLoaded`. `Unload(ctx)` runs the feature's own `OnUnload`, removes it from `featureId2feature`, and marks it unloaded. `TryGetEntity` returns the entity of a feature that has one.
- **The built-in features:**
  - `LoadedEntity` is one entity, such as an NPC, a mob, or the player. Unloading it despawns the entity, which also clears every add-on's components.
  - `TriggerFeature`, for triggers and doors, and `InteractTileFeature`, for interact tiles, hold the world tiles they added as a `RectInt`. Unloading calls `RemoveTriggers(tiles)` or `RemoveTileInteractions(tiles)`, under UnloadFeatures.
  - `SpawnZone` unloads its mobs, then stops ticking with `RemoveSpawnZone`.
- **Parents** implement `IFeatureParent`: a `generatedIdPrefix`, and `TryUnloadChild(ctx, child)`, which decides what unloading a child means and says whether it did. Only a feature's parent unloads it.
  - `LoadedArea`, one per area, is the parent of its records' features, and holds the area's `AreaDataSO` as `data`. Its prefix is the area ID. Startup creates them with `AddLoadedArea(areaId, data)`, and `TryGetLoadedArea(areaId, out area)`, under QueryFeatures, finds one. An area with no data loads nothing. It keeps a slot per record, holding the record's feature while it's loaded:
    - `LoadRecord(ctx, index, catalogue)` loads one record through its feature type and fills its slot. A missing record class, an unregistered type, or a record already loaded throws, naming the area. It returns false and loads nothing for a record whose type loads with the world, such as the player spawn.
    - `LoadAll(ctx, catalogue)` loads every record in bake order and returns how many loaded. A record that throws is logged as an error naming the area and the record, its slot stays empty, and the rest still load.
    - `TryUnloadChild` empties the child's slot before unloading it.
    - `UnloadAll(ctx)` unloads every filled slot's feature, empties the slots, and returns how many unloaded.
    - `TryGetSlot(index, out feature)` reads a slot.
  - `GlobalFeatureParent` holds the player's feature, and refuses to unload it. Its prefix is `global`.
  - `SpawnZone` is the parent of its mobs. See [Spawn zones](npcs.md#spawn-zones).
- **Generated IDs** are `<prefix>#<n>`, such as `test#3`, from `nextGeneratedFeatureId`. Only `AddFeature` and `SpawnEntity` generate one, when they're given no ID.
- **`AddFeature(feature, parent, featureId)`**, under LoadFeatures, adds a feature that isn't an entity, such as a spawn zone. It throws for an empty ID, one already taken, or a feature already added.
- **`TryGetFeature(featureId, out feature)`**, under QueryFeatures, finds a loaded feature, ignoring case. `TryGetFeatureOf(id, out feature)` finds the feature an entity belongs to.

### Loading with the areas

Each area has a loaded flag next to its active flag. `IsAreaLoaded(index)` reads it under ReadAreas. `MarkAreaLoaded` and `MarkAreaUnloaded` set it, under their own permissions, MarkAreasLoaded and MarkAreasUnloaded, which only the lifecycle's two contexts hold.

`FeatureLifecycleSystem` takes the feature type catalogue in its constructor, through `PhaseExecutionManager(catalogue)`, and holds no state.

- **Despawn phase** (`RunDespawnPhase`, with `AreaUnloadingContext`): first, every area that's loaded but no longer active unloads its features (`UnloadAll`) and is marked unloaded. Then unload requests resolve (below).
- **Spawn phase** (`LoadActiveAreas`, with `AreaLoadingContext`): every active area that isn't loaded loads its features (`LoadAll`), skipping records whose [load condition](#load-conditions) doesn't hold, and is marked loaded, before spawn zones tick.
- The lifecycle's contexts hand out `FeatureLoadContext` and `FeatureUnloadContext` with `GetFeatureLoadContext` and `GetFeatureUnloadContext`, under ManageLoads and ManageUnloads, and pass them to the areas and parents. They never add or remove features themselves.
- An area activated in one tick loads in the next tick's spawn phase, and one deactivated unloads in the next tick's despawn phase. An area deactivated and reactivated between two ticks stays loaded.
- Each area load and unload logs its count and time: `Grid World: loaded 7 features in area 'TEST_a' in 0.4 ms.`
- A reloaded area's features start as baked: NPCs on their baked tiles and facings, with new entity IDs, and spawn zones empty with their delay restarted. Generated IDs are new each time. Typed IDs are the same.
- An entity belongs to its home area, so it unloads with that area even if it has walked into another one that's still active. Shipped AIs stay inside their area, so only a cutscene can move one across.

### Requests and the despawn phase

- `RequestUnloadFeature(featureId)`, under RequestUnloads, queues a request. An empty ID throws.
- `RequestRemoveEntity(id)` posts the same request for the entity's feature, read from its `featureId` component. For an entity that's already gone, it logs and queues nothing.
- `FeatureLifecycleSystem.RunDespawnPhase`, the first phase of each tick, unloads inactive areas, then takes the requests in order (`TakeUnloadRequests`, under ManageUnloads) and asks each feature's parent to unload it. A request for a feature that isn't loaded, including one in an area that just unloaded, logs, and one whose parent refuses warns, naming the parent.
- A cutscene that locks a removed entity fast forwards to its end at the start of the cutscene phase. See [Cutscenes](cutscenes.md#removed-entities).

## Progress

Story flags and counters, as integers that only go up. A flag is a key that reaches 1, and a counter is the same key raised further. Part of the [progression milestone](plans/progression.md).

- **`ProgressKeySO`** (Create → Grid World/Progress Key) names one value. Its `id` follows the [feature ID](authoring-areas.md#feature-ids) format and is the save key, so renaming the asset keeps the value. Two keys whose IDs differ only by case share a value.
- **`WorldProgress`** on `world.progress` holds `id2value`. A key never set reads 0. Saving isn't built yet.
- **Functions** in `ProgressFunctions`:

| Function | Permission | What it does |
|---|---|---|
| `GetProgress(key)` | ReadProgress | The value, or 0 |
| `AdvanceProgress(key, amount)` | AdvanceProgress | Adds `amount`. Zero does nothing |
| `RaiseProgress(key, n)` | AdvanceProgress | Sets the value to `n` if that's higher, and otherwise leaves it |

A negative amount or `n`, a null key, and a key with an empty or badly formed ID all throw, naming the key asset. `IPerm_RemoveProgress` is for lowering values. No context holds it, and it has no functions yet.

Cutscenes advance progress with the [builder steps](cutscenes.md#cutscenebuilder) `AdvanceProgress` and `RaiseProgress`, and an `Extend` reads it with `GetProgress` to branch. The root's Inspector lists the values in Play mode. See [`WorldRootBehaviour`](root-view-camera.md#worldrootbehaviour).

### Load conditions

A `ProgressCondition` is a yes or no question about progress, stored with `[SerializeReference]` so conditions nest. Features use them to decide whether they load, and talking NPCs to pick a [talk variant](dialogue.md#talk-variants):

| Class | Holds when |
|---|---|
| `ProgressAtLeast(key, n = 1)` | The key's value is at least `n`. With 1, the flag is set |
| `ProgressNot(condition)` | Its condition doesn't |
| `ProgressAll(conditions)` | Every one of its conditions does |
| `ProgressAny(conditions)` | At least one of its conditions does |

- `Holds(ctx)` needs ReadProgress. `FindError()` returns what's wrong, or null: a missing key, a key with a bad ID, a negative `n`, an empty child, or an empty `All` or `Any` list. It looks inside nested conditions.
- Every feature with an ID has an optional **Load When** condition, and the bake copies it onto the record's `loadWhen`. See [Load conditions](authoring-areas.md#load-conditions).
- `LoadedArea.LoadRecord` first throws if the condition has an error, naming the area and the record. Then, if the condition doesn't hold, it returns false and leaves the record's slot empty, which isn't an error and isn't counted by `LoadAll`. `ignoreConditions: true` loads it anyway, as [the load check](authoring-areas.md#the-load-check) does.
- Conditions are read only when an area loads. A feature already loaded stays, and one skipped stays away, until its area unloads and loads again. A cutscene that should change the world at once removes a feature itself with `RequestUnloadFeature`.

## Startup

`WorldStartup.Load(setup, load, worldData, catalogue)`, called by the root, runs two steps:

1. `AddAreas(setup, areas)`, with `WorldSetupContext`:
   - `WorldValidation.FindError` checks for missing areas, empty or duplicate IDs, and overlapping bounds. Any error throws before anything is added.
   - Every area's tiles are added, with `AddArea(id, tiles, offset)`, which also registers the area and its offset in `areas`, and each area gets its `LoadedArea` with its data.
2. `LoadGlobalFeatures(load, areas, catalogue)`, with `FeatureLoadContext`: every record whose type loads with the world is loaded once, under the global parent. Bad data throws, naming the area, and so does a load condition on one of these records, since they never load again. Records with a missing class or an unknown type are skipped here, and logged when their area loads.

No area loads at startup. The root activates the starting areas, then loads them: see [Root](root-view-camera.md#worldrootbehaviour).

A feature type says it loads with the world by overriding `loadsWithWorld` to return true. Only `PlayerSpawnFeatureType` does, so the camera has a target before any area activates, and reloading the start area doesn't make a second player. Its area never loads that record.

The catalogue comes from `worldData.BuildFeatureCatalogue()`: see [World features](authoring-areas.md#adding-a-world-feature-type). The player spawn throws on a second spawn, and so does `SetPlayer`, under LoadFeatures, if the world already has a player. NPCs and spawn zones are described in [NPCs and AI](npcs.md).

## Interiors and offsets

An area's offset turns its local tiles into world tiles: world = local + offset. Outdoor areas use real world positions, so their offset is 0. Interiors are authored at (0,0), and the bake gives each one an offset that places it away from everything else. See [The bake](authoring-areas.md#interiors).

`TryGetWorldTile(areaId, localTile, out worldTile)`, under ReadAreas, converts a tile given by area ID, as doors and saves store it. It returns false for an unknown area, or a tile outside the area's bounds. `WorldAreas.IndexOf(id)` and `GetOffset(index)` are the lookups behind it.

## Area activation

`AreaActivationSystem` runs once per tick after the phases, and once at startup. It measures from the camera controller's `GetTarget`.

- The current area, the one containing the target's tile, is always active, along with every area touching it. Sharing a corner counts as touching (`AreaActivationSystem.Touches`).
- As a backup, an inactive area also activates when its bounds overlap the view plus the activate margin around the target.
- An active area deactivates only when it doesn't touch the current area and no longer overlaps the view plus the deactivate margin.
- If the target is outside every area, only the margins apply.

The view size and margins are on `WorldSettingsSO`: 15×11 tiles, 4 tiles to activate, and 8 to deactivate. The deactivate margin is never less than the activate margin. The test world's areas run C, A, B from west to east. Starting in A, all three are active. Walking into C deactivates B once it's beyond the margin, and walking back into A activates it again.

In a row of areas A, B, C, entering C deactivates A once it's beyond the margin, and going back into B loads it again. A is a whole area away, so this costs a load but nothing pops into view.

## Scene streaming

`AreaSceneLoader` runs once per frame, after the ticks, and only reads the active flags. Each area's scene is in one of five states: unloaded, loading, loaded, unloading, or failed.

- An active, unloaded area starts an additive `LoadSceneAsync`. An inactive, loaded area starts an `UnloadSceneAsync`.
- A scene mid-load or mid-unload finishes first; the loader catches up on a later frame.
- A scene already open when Play starts counts as loaded, so opening area scenes in the Editor doesn't duplicate them.
- When a scene finishes loading, and for a scene already open at Play, every root object moves by the area's offset, so an interior's art lines up with its world tiles. Outdoor areas have an offset of 0 and don't move.
- Each finished load and unload logs its time: `Grid World: loaded area 'TEST_b' in N ms.`
- A scene that can't load, such as one missing from the build's scene list, logs an error once and is marked failed. It's never tried again.

`IsAreaReady(index)` is true for a loaded or failed scene, and `AreActiveAreasReady(ctx)` is true when every active area's scene is ready and its features have loaded. The screen fade waits on it before fading in, so a failed load shows the area without its art rather than hanging. The bake adds each area scene to the build's scene list, so a failed load normally can't happen.

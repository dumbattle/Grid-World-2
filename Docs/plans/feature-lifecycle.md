# Plan: feature lifecycle milestone

Features and the entities they create load and unload with their areas, following [Feature lifecycle](../../.claude/rules/architecture.md#feature-lifecycle) in the architecture rules. Only an owner removes what it created, and everything else asks through a request. Today every feature registers once at startup and stays.

Status: planned. No slice has started.

## Slice 1: owners and removal requests

Features still load at startup. Only removal changes.

- `IEntityOwner` (`TryRemoveEntity(ctx, id)`) and `RemoveResult` (`Removed`, `NotOwned`, `AlreadyRemoved`), plus `entity2owner` on `WorldInstance`.
- `SpawnEntity(owner, …)`: an NPC record owns its entity, a spawn zone its mobs, and a global owner the player.
- A despawn phase before the spawn phase resolves `RequestRemoveEntity(id)` through the owner and logs requests that removed nothing.
- `SpawnZone` owns its mobs: `TryRemoveEntity` despawns and calls `OnRemoved` directly, replacing the `ForgetRemovedMobs` polling.
- `Despawn` adds the ID to a `removedEntities` hook. The cutscene system reads it at the start of its run and ends every running cutscene that locks a removed entity, through `EndCutsceneAt` and `OnComplete`.
- New permissions `IPerm_RequestRemovals` and `IPerm_ReadRemovedEntities`. `IPerm_DespawnEntities` is held only by `FeatureUnloadContext`.
- Cutscene step `b.RequestRemoveEntity(id)`, which doesn't lock the entity. The Game debug despawn key posts a request.
- Play test: removing a mob with the debug key, its zone respawns one after the delay. Removing an NPC during a cutscene stops the cutscene cleanly.

## Slice 2: loaded features and the load/unload API

Features still load once at startup, through the new API.

- `LoadedFeature` with `Unload(FeatureUnloadContext)`. Each feature type's `Register` becomes `Load(FeatureLoadContext, area, data)`, returning a `LoadedFeature`. Feature slots per area, and `featureId2area` built at startup.
- NPCs: a `LoadedNpc` owns its entity. Removing the entity leaves the slot loaded but empty, so a later unload does nothing.
- Triggers, doors, and interact tiles remember their rectangle and remove it with new `RemoveTriggers` and `RemoveTileInteractions`. `SpawnZone` becomes a `LoadedFeature` and removes itself from `spawnZones`, despawning its mobs.
- `RequestUnloadFeature(featureId)` and the cutscene step `b.RequestUnloadFeature(featureId)`.
- `IPerm_LoadFeatures` and `IPerm_UnloadFeatures`. `TryAddTriggers`, `TryAddTileInteractions`, and `AddSpawnZone` move to `LoadFeatures`. `FeatureLoadContext` replaces `SpawnContext`.
- Validation (open question 1).
- Play test: a test cutscene removes an NPC by feature ID. A symmetry test passes for every built-in feature type.

## Slice 3: loading follows the areas

- A loaded flag per area. `FeatureLifecycleSystem`, stateless, unloads areas whose active flag is off in the despawn phase, and loads areas whose active flag is on in the spawn phase.
- The player spawn's type loads at startup into the global owner, so the camera has a target before any area activates. The root runs one load pass after the first activation, so the first frame shows everything.
- `TestWorld.LoadAllAreas`, and the startup-based tests move to it.
- Play test: walk out of the start area and back. Its NPCs and mobs are gone while away, then reset to their baked tiles.

## Open questions, for slice 2

1. **Validation:** instead of `Validate` methods in the bake, a load-everything check that loads every area into a scratch world, unloads it, and checks nothing is left but the player. It reuses the checks Load already throws, and catches missed cleanup too. It would run in an EditMode test and at startup in the Editor and development builds. Lean: yes, and update the architecture rule to match.
2. **Unload holds:** nothing needs `b.HoldUnloads()` yet, since a door locks only the player, who is global. Lean: build it when something uses it.
3. **Save stubs:** leave `Save` and the save data out of the code until saving is designed. Lean: leave them out.

## Later, not in this milestone

- `b.HoldUnloads()`, when a cutscene needs its areas kept.
- `Save(writer, detailed)` and reading save data in Load.
- Revisit the AI's pause-when-inactive option once loaded and active can differ only during a hold.

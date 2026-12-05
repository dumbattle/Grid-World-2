# Plan: feature lifecycle milestone

Features and the entities they create load and unload with their areas, following [Feature lifecycle](../../.claude/rules/architecture.md#feature-lifecycle) in the architecture rules. Every loaded feature has a feature ID and a parent. Only the parent unloads a feature, and everything else asks through `RequestUnloadFeature`. Today every feature registers once at startup and stays.

Status: slice 1 was first built with entity owners (`IEntityOwner`, `entity2owner`, `RequestRemoveEntity`), not committed. The design then moved to feature parents and generated IDs, so slice 1 is being reworked to the shape below. Its despawn phase, cutscene ending, and `b.RequestRemoveEntity` step carry over.

## Slice 1: loaded features, parents, and one unload request

Features still load at startup. Only removal changes.

- `LoadedFeature`, with its feature ID, its parent, and `Unload(FeatureUnloadContext)`. A parent's `TryUnloadChild(ctx, feature)` decides what unloading a child means, and says whether it did.
- Parents: a minimal `LoadedArea` for each area's records, and a global parent that holds the player's feature and refuses to unload it. Startup puts each record's feature under its area.
- `featureId2feature` on `WorldInstance` replaces `entity2owner` and `featureId2entity`. A feature is added when it loads and removed when it unloads. `TryGetEntity(featureId)` goes through the feature.
- Every entity has a `featureId` component: `SpawnEntity(feature, …)` sets it. A baked NPC's is its own ID, and a mob's is the mob's own generated ID.
- Generated IDs: one counter on `WorldInstance`, shaped `<parent id>#<n>`, or `<area id>#<n>` when the parent has no ID. Authored NPCs and spawn zones left without a typed ID get one.
- NPCs: a `LoadedNpc` holds its entity. Unloading it despawns the entity.
- Spawn zones: `SpawnZone` becomes a `LoadedFeature` under its area, and is the parent of its mobs. Each mob is a small `LoadedMob` feature with a generated ID. Unloading a mob despawns it, drops it from the zone's list, and calls `OnRemoved`, replacing the `ForgetRemovedMobs` polling. The zone unloading itself comes in slice 2.
- The despawn phase, before the spawn phase, resolves `RequestUnloadFeature(featureId)` through `featureId2feature` and the feature's parent, and logs requests that unloaded nothing. `RequestRemoveEntity(id)` reads the entity's `featureId` and posts the same request.
- At the start of its run, the cutscene system checks each running cutscene's locked entities with `EntityExists`, and ends every cutscene that locks one that's gone, through `OnComplete` and `EndCutsceneAt`. The parent controls an entity's lifetime and the lock only its behaviour, so a removal never waits for a cutscene. Checking existence catches removals made between ticks too, and IDs are never reused, so it can't be wrong.
- New permission `IPerm_RequestUnloads`. `IPerm_DespawnEntities` is held only by `FeatureUnloadContext`.
- Cutscene steps `b.RequestUnloadFeature(featureId)` and `b.RequestRemoveEntity(id)`, which don't lock the entity. If the cutscene locks it anyway, its removal doesn't end that cutscene, so an NPC can walk off and vanish mid-cutscene. Other cutscenes that lock it still end. The Game debug despawn key posts a request.
- Removed from the first build: `IEntityOwner`, `RemoveResult`, `NpcOwner`, `GlobalEntityOwner`, `entity2owner`, and `IPerm_RequestRemovals`.
- Play test: removing a mob with the debug key, its zone respawns one after the delay. Removing an NPC during a cutscene stops the cutscene cleanly. Logs show generated IDs such as `meadow_zone#3`.

## Slice 2: every feature type loads and unloads

Features still load once at startup, through the new API.

- Each feature type's `Register` becomes `Load(FeatureLoadContext, parent, data)`, returning a `LoadedFeature`. `LoadedArea` gains feature slots, tracked as loaded or unloaded.
- Triggers, doors, and interact tiles remember their rectangle and remove it with new `RemoveTriggers` and `RemoveTileInteractions`. A spawn zone unloads its mobs, then removes itself from `spawnZones`.
- `IPerm_LoadFeatures` and `IPerm_UnloadFeatures`. `TryAddTriggers`, `TryAddTileInteractions`, and `AddSpawnZone` move to `LoadFeatures`. `FeatureLoadContext` replaces `SpawnContext`.
- Validation (open question 1).
- Play test: a test cutscene unloads a trigger by feature ID, and stepping on its tiles does nothing. A symmetry test passes for every built-in feature type.

## Slice 3: loading follows the areas

- A loaded flag per area. `FeatureLifecycleSystem`, stateless, unloads areas whose active flag is off in the despawn phase, and loads areas whose active flag is on in the spawn phase.
- The player spawn's type loads at startup under the global parent, so the camera has a target before any area activates. The root runs one load pass after the first activation, so the first frame shows everything.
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
- Cutscene locks by feature ID. `RunningCutscene.removing` holds the entities a cutscene asked to remove, so their removal doesn't end it. Locks hold only entities today. If a cutscene needs to lock other features, such as a prop or trigger, locks and `removing` could store feature IDs instead.

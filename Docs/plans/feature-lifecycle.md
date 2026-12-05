# Plan: feature lifecycle milestone

Features and the entities they create load and unload with their areas, following [Feature lifecycle](../../.claude/rules/architecture.md#feature-lifecycle) in the architecture rules. Every loaded feature has a feature ID and a parent. Only the parent unloads a feature, and everything else asks through `RequestUnloadFeature`. Today every feature registers once at startup and stays.

Status: slice 1 is done, along with cutscene fast forwarding and `TryGet` entity reads, which came out of it. Slice 2 is next.

## Slice 1: loaded features, parents, and one unload request (done)

Features still load at startup. Only removal changed. The [system docs](../world-and-areas.md#features-and-unloading) describe it as built.

- `LoadedFeature`, with its feature ID, its parent, and `Unload(FeatureUnloadContext)`. A parent's `TryUnloadChild(ctx, feature)` decides what unloading a child means, and says whether it did.
- Parents: a `LoadedArea` for each area's records, and a `GlobalFeatureParent` that holds the player's feature and refuses to unload it. Each feature type's `Register` gets its area's `LoadedArea` as the parent.
- `featureId2feature` on `WorldInstance` holds every loaded feature. `TryGetEntity(featureId)` goes through the feature.
- Every entity belongs to a `LoadedEntity` feature, and has a `featureId` component. `SpawnEntity(parent, …)` creates both, generating the ID if none is given.
- Generated IDs are `<prefix>#<n>`, from one counter on `WorldInstance`. The parent gives the prefix: an area its ID, a spawn zone its feature ID, and the global parent `global`.
- Spawn zones are features under their area, and the parents of their mobs. Unloading a mob despawns it and calls `OnRemoved`.
- The despawn phase, before the spawn phase, resolves `RequestUnloadFeature(featureId)` through the feature's parent, and logs requests that unloaded nothing. `RequestRemoveEntity(id)` posts the same request for the entity's feature.
- At the start of its run, the cutscene system fast forwards and ends every cutscene that locks a removed entity, unless the cutscene asked for that removal itself.
- Permissions: `IPerm_LoadFeatures` for adding features in general, `IPerm_UnloadFeatures`, `IPerm_RequestUnloads`, and the read-only `IPerm_QueryFeatures`. `IPerm_DespawnEntities` is held only by `FeatureUnloadContext`.
- Cutscene steps `b.RequestUnloadFeature(featureId)` and `b.RequestRemoveEntity(id)`, which don't lock the entity. The Game debug despawn key posts a request.

### Follow-ups built with it

- **Fast forwarding:** LPE's `ISequence.FastForward()` finishes a sequence within one call. A removal fast forwards the cutscenes that lock the entity instead of ending them on the spot, so a fade out is always followed by its fade in. See [Cutscenes](../cutscenes.md#fast-forwarding).
- **`TryGet` reads:** every query keyed by an entity ID is a `TryGet`, so an `Extend` that runs after a removal handles the missing entity. See the Entities rules in [architecture.md](../../.claude/rules/architecture.md#entities).
- **Test cutscene:** the fader NPC in `TEST_a` fades out and back in, for checking fast forwarding by hand.

## Slice 2: every feature type loads and unloads

Features still load once at startup, through the new API.

- Each feature type's `Register` becomes `Load(FeatureLoadContext, parent, data)`, returning a `LoadedFeature`. `LoadedArea` gains feature slots, tracked as loaded or unloaded.
- Triggers, doors, and interact tiles remember their rectangle and remove it with new `RemoveTriggers` and `RemoveTileInteractions`. A spawn zone unloads its mobs, then removes itself from `spawnZones`.
- `TryAddTriggers`, `TryAddTileInteractions`, and `AddSpawnZone` move to `IPerm_LoadFeatures`. `FeatureLoadContext` replaces `SpawnContext`.
- Validation: a load-everything check over the baked area data (decision 1).
- Play test: a test cutscene unloads a trigger by feature ID, and stepping on its tiles does nothing. A symmetry test passes for every built-in feature type.

## Slice 3: loading follows the areas

- A loaded flag per area. `FeatureLifecycleSystem`, stateless, unloads areas whose active flag is off in the despawn phase, and loads areas whose active flag is on in the spawn phase.
- The player spawn's type loads at startup under the global parent, so the camera has a target before any area activates. The root runs one load pass after the first activation, so the first frame shows everything.
- `TestWorld.LoadAllAreas`, and the startup-based tests move to it.
- Play test: walk out of the start area and back. Its NPCs and mobs are gone while away, then reset to their baked tiles.

## Decisions for slice 2

1. **Validation:** a load-and-unload check replaces `Validate` methods in the bake. It loads baked area data into a scratch world, unloads it, and checks nothing is left but the player, so it also catches missed cleanup. Each feature type's `Load` keeps its own basic checks and throws on bad data, and the check reports those, naming the area. It runs:
   - **On bake,** for the area just baked, so an error shows when the scene is saved.
   - **Manually,** over the whole world, from a menu command, mainly before builds and while testing. A test or a build step can call the same entry point.

   Neither has the root, so the bake and the menu command need another way to get the feature type catalogue, including the game's own types. How the game supplies it in the Editor is the first thing to settle when slice 2 is planned.
2. **Unload holds:** deferred. Nothing needs `b.HoldUnloads()` yet, since a door locks only the player, who is global. Build it when a cutscene first needs its areas kept, such as one that locks an NPC across a door; it's listed under Later.
3. **Save stubs:** left out of the code. No `Save` method and no save data parameter on `Load` until saving is designed.

## Later, not in this milestone

- `b.HoldUnloads()`, when a cutscene needs its areas kept.
- `Save(writer, detailed)` and reading save data in Load.
- Revisit the AI's pause-when-inactive option once loaded and active can differ only during a hold.
- Skippable cutscenes, using the same fast forward, probably opted into per cutscene.
- Cutscene locks by feature ID. `RunningCutscene.removing` holds the entities a cutscene asked to remove, so their removal doesn't end it. Locks hold only entities today. If a cutscene needs to lock other features, such as a prop or trigger, locks and `removing` could store feature IDs instead.

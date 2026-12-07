# Plan: feature lifecycle milestone

Features and the entities they create load and unload with their areas, following [Feature lifecycle](../../.claude/rules/architecture.md#feature-lifecycle) in the architecture rules. Every loaded feature has a feature ID and a parent. Only the parent unloads a feature, and everything else asks through `RequestUnloadFeature`. Every feature still loads once at startup, until slice 3.

Status: done. All three slices are built, along with cutscene fast forwarding and `TryGet` entity reads, which came out of slice 1. Unload holds and saving are under [Later](#later-not-in-this-milestone).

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

## Slice 2: every feature type loads and unloads (done)

Features still load once at startup, through the new API. The [system docs](../world-and-areas.md#features-and-unloading) describe it as built.

- Each feature type's `Register` became `Load(FeatureLoadContext, parent, area, data)`, returning a `LoadedFeature`. `LoadedArea` keeps a slot per record, with `LoadRecord`, `LoadAll`, and `UnloadAll`.
- `TriggerFeature`, for triggers and doors, and `InteractTileFeature` each own their tiles as a `RectInt`, and remove them with `RemoveTriggers` and `RemoveTileInteractions`. A spawn zone unloads its mobs, then removes itself from `spawnZones`.
- NPC add-ons lost `Validate`: each add-on's `Load` checks its own data, and AI add-ons override `NpcAIData.Check`.
- `FeatureLoadContext` replaced `SpawnContext`. `TryAddTriggers`, `TryAddTileInteractions`, `AddSpawnZone`, `GetGlobalParent`, and `SetPlayer` moved to `IPerm_LoadFeatures`, and `SetPlayer` throws if there's already a player. `WorldSetupContext` holds only `IPerm_InitializeWorld`, and startup splits into `AddAreas` and `LoadAllAreas`.
- The catalogue comes from `WorldDataSO.BuildFeatureCatalogue()`: an optional `WorldFeatureTypesSO` on the world data, or the built-in types without one. The root, the bake, and the menu command all use it.
- `WorldLoadCheck` runs on bake for the area just baked, and from **Grid World → Check World Loading** over every world. See [The load check](../authoring-areas.md#the-load-check).
- Play test: an interact tile on top of the wall block in `TEST_a` unloads `TEST_a_dance_trigger` by its feature ID.

## Slice 3: loading follows the areas (done)

The [system docs](../world-and-areas.md#loading-with-the-areas) describe it as built.

- A loaded flag per area on `WorldAreas`. `FeatureLifecycleSystem`, stateless, unloads loaded areas whose active flag is off in the despawn phase, before resolving requests, and loads active areas that aren't loaded in the spawn phase, before spawn zones tick.
- Loading and unloading run on their own contexts, `AreaLoadingContext` and `AreaUnloadingContext`. Only they can set the loaded flag (`IPerm_MarkAreasLoaded`, `IPerm_MarkAreasUnloaded`), and they hand areas a `FeatureLoadContext` or `FeatureUnloadContext` under `IPerm_ManageLoads` and `IPerm_ManageUnloads`. Taking unload requests moved to `IPerm_ManageUnloads`, so a feature can't change which areas count as loaded.
- Feature types that load with the world, only the player spawn so far (`loadsWithWorld`), load once at startup under the global parent through `WorldStartup.LoadGlobalFeatures`, and their records are skipped when an area loads. Startup loads no area. The root runs activation and one load pass before the first frame.
- `AreActiveAreasReady` also needs each active area loaded, so a door's fade-in waits for the features.
- Each area's load and unload logs its feature count and time.
- Tests load with `TestWorld.LoadWorld`, which loads every record strictly and marks each area loaded and active. `AreaLoadingTests` covers the new behaviour.
- Play test: walk out of the start area and back, and through the house door. NPCs and mobs are gone while away, then reset to their baked tiles.

## Decisions made for slice 3

1. **Occupied tiles:** an NPC whose baked tile holds something from outside its area, such as the player or a neighbouring area's NPC, loads on the nearest free tile and logs it. Two of an area's own features on one tile still throw.
2. **Errors at runtime:** a record that throws as its area loads is caught and logged, and the rest of the area still loads and is marked loaded. The load check is what finds bad data before play.
3. **NPCs crossing areas:** accepted. An NPC that walks into a neighbouring area vanishes when its home area unloads. Listed in [open decisions](../open-decisions.md#checks-and-open-items-from-settled-design).
4. **Logging:** one line per area load and unload, with the count and time.
5. **AI pause:** the pause-when-inactive option stays, to revisit once unload holds exist.

## Decisions made for slice 2

1. **Validation:** a load-and-unload check replaces `Validate` methods. Each feature type's `Load` keeps its own basic checks. The check runs on bake for one area, and manually over the whole world; not at startup or as an automatic test. A game supplies its types to the Editor through its `WorldFeatureTypesSO` subclass on the world data.
2. **Unload holds:** deferred. Nothing needs `b.HoldUnloads()` yet, since a door locks only the player, who is global. Build it when a cutscene first needs its areas kept, such as one that locks an NPC across a door; it's listed under Later.
3. **Save stubs:** left out of the code. No `Save` method and no save data parameter on `Load` until saving is designed.

## Later, not in this milestone

- `b.HoldUnloads()`, when a cutscene needs its areas kept.
- `Save(writer, detailed)` and reading save data in Load.
- Revisit the AI's pause-when-inactive option once loaded and active can differ only during a hold.
- Skippable cutscenes, using the same fast forward, probably opted into per cutscene.
- Cutscene locks by feature ID. `RunningCutscene.removing` holds the entities a cutscene asked to remove, so their removal doesn't end it. Locks hold only entities today. If a cutscene needs to lock other features, such as a prop or trigger, locks and `removing` could store feature IDs instead.

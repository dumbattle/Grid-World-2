# Grid World 2: Docs Index

Orientation map for the project. Keep it short and current; add one line per system as it's built and approved.

## Status

The first slice is done: a player walks and runs across two touching areas, with baked tile data, walls, and area scenes streaming in and out. Placed NPCs spin, wander, or patrol, and spawn zones keep mobs alive while their area is active. **Grid World → Test → Create Test World** builds the test world; open `TEST_Main` and press Play. Entities have pooled sprites only while they're in an active area, and play idle and walk animations in four directions when their definition has an animation set. The NPC milestone's three slices are done: placed NPCs with AI, spawn zones with despawning, and sprites streaming with their areas. NPCs, spawn zones, and the player spawn have world-unique IDs, checked in the Inspector, the Scene view, the bake, and at startup, and fixed in **Grid World → Fix Feature IDs**. Cutscenes walk, turn, and teleport entities while locking them from input and AI; in `TEST_Main`, face an NPC and press Space to play the test one. Facing an NPC or a tile with an interaction and pressing interact starts its cutscene: in `TEST_a`, try the greeter above the spawn and the bottom of the wall block. Cutscenes show dialogue in a text box, page by page and letter by letter, with the speaker's name, icon, and text blip: talk to the NPC left of the spawn, or read the sign on the right of the wall block. A dialogue can end with choices, and the cutscene branches on the pick: face the left of the wall block. The box's look comes from a default style sheet that a game's own sheets override, and each dialogue shows at the top or bottom. Triggers start a cutscene when the player steps onto their tiles: walk three tiles down from the spawn. Doors fade the screen out, move the player to another area, and fade back in once it has loaded: walk into the house east of the wall block, and out over its mat. Interiors are authored at (0,0), and the bake places them below the outdoor areas. Map specs and `mapread.py` use local bounds, and a spec's `interior: true` header builds an interior. Feature edit files can add features, attach and detach their add-ons, and set cutscene classes, load conditions, talk variants, and the fields inside them. Dialogue files in `Maps/dialogue/` create and update dialogue assets, and `mapread.py dialogue` exports them. Asset files in `Maps/assets/` do the same for entity definitions, speakers, and progress keys, exported by `mapread.py assets`. **Grid World → Authoring** lists every spec, edit file, asset file, and dialogue file under its area, checks what each would change, and applies them. Every baked record loads as a feature with a parent when its area becomes active, and unloads when it goes inactive, removing exactly what it added: walk away from an NPC and back, and it's on its baked tile again. Anything removed goes through an unload request resolved in the despawn phase: face the top of the wall block and press interact to turn off the dance trigger. Each bake loads and unloads its area in a scratch world to catch bad data, and **Grid World → Check World Loading** checks every area. A cutscene that locks a removed entity fast forwards to its end, so it never leaves the screen black: talk to the fader right of the spawn and press Enter while it's dark. Cutscenes can advance progress keys, which only go up, and branch on them; the root's Inspector lists the values in Play mode. Any feature with an ID can have a load condition on progress, checked each time its area loads, and a talking NPC can say a different line while a progress condition holds: talk to the elder near the top of `TEST_a`, and the talker left of the spawn says something new; go into the house and back out, and a friend has appeared; and the trigger near the bottom-left corner works only once. Remaining design questions and unbuilt work are in [open decisions](open-decisions.md).

## Systems

Design rules are in [architecture.md](../.claude/rules/architecture.md). The docs below describe the code as it is.

| System | Doc | Key types |
|---|---|---|
| World state and contexts | [world-and-areas.md](world-and-areas.md#worldinstance) | `WorldInstance`, `WorldFunctionContext`, the `IPerm_*` markers |
| Entities | [world-and-areas.md](world-and-areas.md#worldinstance) | `EntityIDManager`, `EntityComponent<T>`, `EntityComponentManager`, `EntityDefinitionSO` |
| Spawning and despawning | [world-and-areas.md](world-and-areas.md#spawning-and-despawning) | `SpawnFunctions`, `EntityComponentStore` |
| Features and unloading | [world-and-areas.md](world-and-areas.md#features-and-unloading) | `LoadedFeature`, `LoadedEntity`, `TriggerFeature`, `InteractTileFeature`, `IFeatureParent`, `LoadedArea`, `GlobalFeatureParent`, `FeatureFunctions`, `FeatureLifecycleSystem`, `AreaLoadingContext`, `AreaUnloadingContext`, `FeatureLoadContext`, `FeatureUnloadContext` |
| Progress | [world-and-areas.md](world-and-areas.md#progress) | `ProgressKeySO`, `WorldProgress`, `ProgressFunctions`, `WorldRootBehaviourEditor` |
| Load conditions | [world-and-areas.md](world-and-areas.md#load-conditions), [authoring-areas.md](authoring-areas.md#load-conditions) | `ProgressCondition`, `ProgressAtLeast`, `ProgressNot`, `ProgressAll`, `ProgressAny`, `ProgressConditionPickerDrawer`, `SerializeReferencePickerDrawer`, `ProgressKeyChecks`, `ProgressKeySOEditor` |
| Startup | [world-and-areas.md](world-and-areas.md#startup) | `WorldStartup`, `WorldValidation`, `WorldSetupContext` |
| Areas and streaming | [world-and-areas.md](world-and-areas.md#area-activation) | `WorldAreas`, `AreaActivationSystem`, `AreaSceneLoader` |
| Interiors | [authoring-areas.md](authoring-areas.md#interiors) | `InteriorLayout`, `AreaBaker.PlaceInteriors`, `TryGetWorldTile` |
| Tile data | [tiles-and-movement.md](tiles-and-movement.md#tile-data) | `TileBits`, `AreaTiles`, `WorldTiles`, `TileOccupancy` |
| Movement and phases | [tiles-and-movement.md](tiles-and-movement.md#a-tick) | `PhaseExecutionManager`, `MovementSystem`, `Step`, `MoveRequest` |
| NPCs and AI | [npcs.md](npcs.md) | `NpcBehaviour`, `NpcAddonBehaviour`, `NpcFeatureType`, `EntityAI`, `AISystem`, `SpinAI`, `WanderAI`, `PatrolAI`, `TileSpace`, `TileSpaces`, `RegionSpaceInspector` |
| Spawn zones | [npcs.md](npcs.md#spawn-zones) | `SpawnZoneBehaviour`, `SpawnAIBehaviour`, `SpawnZoneData`, `SpawnZoneFeatureType<TData>`, `SpawnZone`, `SpawnSystem` |
| Cutscenes | [cutscenes.md](cutscenes.md) | `ICutscene`, `CutsceneBuilder`, `CutsceneSystem`, `CutsceneSystemContext`, `CutsceneContext`, `CutsceneBuildContext`, `RunningCutscene`, `WalkStepsSequence`, `ExtendSequence`, `TeleportFunctions`, and LPE's `ISequence.FastForward` |
| Interaction | [interaction.md](interaction.md) | `WorldInteractions`, `InteractionSystem`, `InteractAttempt`, `InteractTileBehaviour`, `NpcInteractBehaviour`, `CutscenePickerAttribute` |
| Triggers | [triggers.md](triggers.md) | `StepCompleted`, `WorldTriggers`, `TriggerSystem`, `TriggerContext`, `TriggerBehaviour`, `TriggerFeatureType` |
| Screen fade | [cutscenes.md](cutscenes.md#the-screen-fade) | `ScreenFadeState`, `ScreenFadeTarget`, `FadeSequence`, `ScreenFadeUIContext`, `ScreenFadeBehaviour` |
| Doors | [doors.md](doors.md) | `DoorCutscene`, `DoorBehaviour`, `DoorData`, `DoorFeatureType` |
| Dialogue | [dialogue.md](dialogue.md) | `DialogueSO`, `DialoguePage`, `SpeakerSO`, `DialogueRequest`, `DialogueBox`, `DialogueBoxBehaviour`, `DialogueBoxPosition`, `DialogueBoxSettingsSO`, `DialogueTextReveal`, `DialogueUIContext`, `TalkCutscene`, `ShowDialogueCutscene`, `NpcTalkBehaviour`, `TalkVariant` |
| Player input | [tiles-and-movement.md](tiles-and-movement.md#player-input) | `PlayerInputSystem`, `PlayerInput`, `PlayerControlState` |
| Root and tick loop | [root-view-camera.md](root-view-camera.md#worldrootbehaviour) | `WorldRootBehaviour`, `TickClock`, `TestWorldRootBehaviour` (Game) |
| Rendering | [root-view-camera.md](root-view-camera.md#worldview) | `WorldView`, `RenderContext`, `RenderFunctions`, `PlaceholderSprites` |
| Entity animation | [root-view-camera.md](root-view-camera.md#animation) | `EntityAnimationSO`, `DirectionalClips`, `SpriteClip`, `EntityAnimationRules`, `EntityAnimationSheet` |
| Camera | [root-view-camera.md](root-view-camera.md#camera) | `ICameraController`, `FollowCameraController`, `CameraView` |
| Authoring and bake | [authoring-areas.md](authoring-areas.md) | `AreaBehaviour`, `LogicLayerBehaviour`, `TilePropertyTableSO`, `AreaDataSO`, `WorldDataSO`, `AreaBaker`, `WorldLoadCheck` |
| New Area window | [authoring-areas.md](authoring-areas.md#making-an-area-scene) | `NewAreaWindow`, `NewAreaCreator`, `NewAreaRules` |
| Delete Area | [authoring-areas.md](authoring-areas.md#deleting-an-area) | `AreaDeleter` |
| Authoring window | [authoring-areas.md](authoring-areas.md#the-authoring-window) | `AuthoringWindow`, `AuthoringIndex`, `AuthoringFilter`, `AuthoringCheck` |
| Area specs and previews | [authoring-areas.md](authoring-areas.md#drafting-areas-from-specs) | `MapSpecParser`, `MapSpecChecks`, `MapSpecBuilder`, `MapSpecDiff`, `MapSpecApplier`, `AreaPreviewExporter`, `Tools/mapread.py` |
| World features | [authoring-areas.md](authoring-areas.md#adding-a-world-feature-type) | `WorldFeatureBehaviour`, `WorldFeatureType<TData>`, `WorldFeatureCatalogue`, `WorldFeatureTypesSO`, `PlayerSpawnBehaviour` |
| Feature IDs | [authoring-areas.md](authoring-areas.md#feature-ids) | `FeatureIds`, `IdentifiedFeatureBehaviour`, `IdentifiedFeatureData`, `FeatureIdChecks`, `FeatureIdIndex`, `FeatureIdWindow`, `mapread.py features` |
| Feature edits | [authoring-areas.md](authoring-areas.md#editing-features-from-text) | `FeatureEditParser`, `FeatureEditValues`, `FeatureEditApplier`, `FeatureEditCommands`, `SerializeReferenceTypes` |
| Asset files | [authoring-areas.md](authoring-areas.md#writing-assets-from-text) | `AssetFileParser`, `AssetFileImporter`, `AssetFileImportCommands`, `mapread.py assets` |
| Dialogue files | [authoring-areas.md](authoring-areas.md#writing-dialogue-from-text) | `DialogueFileParser`, `DialogueImporter`, `DialogueChanges`, `DialogueImportCommands`, `mapread.py dialogue` |
| Test world | [authoring-areas.md](authoring-areas.md#the-test-world) | `CreateTestWorld` |

## Plans

- [Doors and interiors milestone](plans/doors.md): done: triggers, interiors, the fade, and doors are built.
- [NPC dialogue milestone](plans/npc-dialogue.md): done: the three slices, speakers, typewriter text, choices, and box styles are built.
- [Feature lifecycle milestone](plans/feature-lifecycle.md): done: loaded features with parents, one unload request, cutscene fast forwarding, every feature type loading and unloading, the load check, and features loading and unloading with their areas.
- [Authoring catch-up milestone](plans/authoring-catch-up.md): done: interiors in specs, readable and editable cutscenes, adding features from text, and dialogue from text.
- [Progression milestone](plans/progression.md): done: progress state, load conditions, conditional talk, and authoring them from text are built.
- [Demo world milestone](plans/demo-world.md): in progress: asset files and the first Demo pieces (`ProgressIs`, conditional, question, and gate cutscenes) are built, section 1 (the village) is outlined, and the plot, eight gates, and Demo mechanics (gate cutscenes, a wood choice, switches, positioning NPCs, herding, races, boulders, ice, escort, stealth) are designed, with four core changes to propose; next, a playable world built through the authoring path.

## Related

- [LPE library docs](../Unity%20Project/Assets/2.%20Scripts/LPE/Docs/README.md)
- The previous project, `../../Grid World` (Unity 2020.3), is a reference for ideas only. Don't port from it unless asked.

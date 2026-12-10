# Architecture

The goal is a base that other games can be built on, so these rules favor a clean boundary and simple, testable logic.

## Framework and game are separate assemblies

| Assembly | Folder | Contains | May reference |
|---|---|---|---|
| `LPE_ASM` | `2. Scripts/LPE/` | Existing library | Unity |
| `GridWorld` | `2. Scripts/GridWorld/` | Reusable overworld framework | LPE, Unity |
| `Game` | `2. Scripts/Game/` | Optional: test code that exercises the framework | GridWorld, LPE, Unity |
| `Demo` | `2. Scripts/Demo/` | The demo world's code, built on the framework's extension points. See [the demo world plan](../../Docs/plans/demo-world.md) | GridWorld, LPE, Unity |

- **The framework never references `Game`.** The `.asmdef` files enforce this. Don't work around them with reflection, string lookups, or statics.
- **`Game` is for testing only, if it's used at all.** Real functionality goes in `GridWorld`, and no real game is built in this project. Create `Game` only when a test needs it.
- **The test for framework code:** would a different game on this base want it unchanged? If it names a specific character, place, item, or story beat, it doesn't belong in `GridWorld`.
- The framework exposes interfaces, events, and ScriptableObject definitions. Games plug into them.
- **No speculative extension points.** Add one when real code needs it, not because a future game might.

## The grid is the truth

- An entity's logical position is an integer tile coordinate (`Vector2Int`). Sprite positions are derived from it and never read back into logic.
- A move claims the target tile and releases the old tile when the step begins, then animates over a fixed number of ticks. See [Movement](#movement).
- **No Unity physics for movement or collision.** Walkability and occupancy are grid queries.
- Tilemaps are the authoring format. Tile properties (walkable, ledge, grass, and so on) are data the framework queries through one interface, so logic doesn't depend on `Tilemap` directly.
- Directions use `LPE.Direction4`. Characters always have a facing direction, and interaction targets the tile they face.

## World and areas

- A game has one world with one integer tile coordinate space. There are no separate maps.
- The world is made of hand-authored rectangular areas of any size, each in its own scene. Outdoor areas touch their neighbours and use real world positions.
- Interiors, caves, and upper floors are areas too. Each is authored at (0,0), and the bake step gives it a world offset. A door is a cutscene: fade, teleport, fade.
- Doors and saves store an area ID plus a local tile, never raw world coordinates, because offsets can change.

### Tile data is always loaded, features load with their areas

- A bake step converts each area's tilemaps into plain tile data. It runs on scene save and before builds.
- All tile data stays in `WorldInstance` for the whole world, so walkability, pathfinding, and teleports work everywhere.
- Features, and the entities they create, exist only while their area is loaded. See [Feature lifecycle](#feature-lifecycle).
- All state stays on `WorldInstance`, loaded features included. Logic loads from area data assets, never from scenes, so it never depends on an area's scene being loaded.
- Tile changes during play are stored separately from the baked data and saved.
- All tile lookups go through one query interface. Don't build region paging for tile data unless measurements show a need.

### Loading

- `WorldInstance` tracks which areas are active, updated once per tick after the phases. The area the camera target stands in is always active, along with every area touching it at an edge or corner.
- As a backup, an area also becomes active within the target's view plus a margin. It goes inactive only once it doesn't touch the target's area and is beyond a larger margin, so stepping across a border doesn't cause reloads. Both margins live in the world settings, defaulting to 4 and 8 tiles.
- Area scenes load additively and asynchronously to follow those flags. A persistent main scene holds the root, camera, and UI. A scene already open when Play starts counts as loaded.
- Each load and unload is logged with its time, so hitches show up.
- Scene loading runs outside the phases and doesn't change world state. A late scene load only makes visuals appear late. Features load in the phases, from the same flags. See [Feature lifecycle](#feature-lifecycle).
- Entity sprites exist only in active areas.
- A door's fade holds until the destination area is loaded.

### Simulation

- Entities in unloaded areas don't exist, so they don't simulate. Loaded and active differ only while an unload is held, and an NPC's AI can read the active flag and choose to pause then. Logic reads the active and loaded flags, never the scene load state.

### Editor

- A "Go to area" window jumps the Scene view to any area.

## Tile data

- Each area stores one `ushort` per tile. The low 8 bits belong to the framework and the high 8 belong to the game, which names them in its own code.
- Framework bits: 4 for whether a tile can be entered by a step moving in each direction, and 4 reserved. For example, `EnterRight` lets a step moving right enter the tile.
- All logic goes through one lookup: tile changes first, then the area, then its array.
- A tile outside every area is blocked, and so is an unpainted tile inside one.
- Overlapping areas are a bake error, so every tile belongs to at most one area.
- There's one level per tile, with no height. Upper floors and caves are separate areas, and bridges are walk-over only.

### Authoring

- A `TilePropertyTableSO` on the world data maps each tile asset to its tile data, so tiles aren't subclassed and rule tiles work unchanged. An unlisted tile on a logic layer bakes as blocked, with a warning.
- Only tilemaps marked with `LogicLayerBehaviour` count, and the topmost tile wins, by sorting layer and then order in layer.
- An area scene has one `AreaBehaviour` on its grid, holding the area ID, bounds, and data assets. The bake adds the area to the world data and its scene to the build's scene list.
- An optional hidden override tilemap handles exceptions, such as an invisible wall.

## Entities

- An entity is just an `EntityID`. Its data lives in `EntityComponent<T>` stores keyed by ID, owned by `EntityComponentManager`. This follows the RTS project's pattern, but the code is rewritten to our style rather than copied.
- A few common components cover most cases: `tile`, `facing`, `definition`, `featureId`, `step`, `scripted`, `ai`, and `dialogue`. Specialized behaviour gets its own component.
- Marker components signal by presence alone and hold no data.
- A read exposes a whole struct only when its fields are always read together.
- Components are added only through `EntityComponentManager.Register`. A store's `Add` is `internal`.
- An entity's area is worked out from its tile, so nothing updates when it crosses a border.
- The player is a normal entity. `WorldInstance` stores its ID for input and tie-breaks.
- Stores start out backed by a `Dictionary`, hidden behind the store's API. Don't use `FreeList` for them: it can't report which slots are occupied, and entities are rarely removed. If profiling shows a need, switch to arrays indexed by ID, which needs an LPE change to read the int inside `EntityID`.
- There's no entity type index or `EntityTypeIdentifier`. Components say what an entity is, and a `tile2entity` occupancy lookup covers spatial queries.

### Placement and IDs

- Entities are placed as marker objects in area scenes. The bake step exports each one to the area's data: definition, local tile, facing, and feature ID, if one was typed.
- A baked entity is created when its area loads and removed when it unloads, reset to its baked tile and facing each time. Marker objects don't take part at runtime.
- When an area's scene loads, pooled sprites are created for the entities currently in it, wherever they've walked to.
- `EntityID` is a runtime handle. It's never reused and never saved, and an entity gets a new one each time its area loads. Saves and cutscenes refer to baked entities by their typed feature ID.
- Anything kept past one tick refers to an entity by ID and looks it up with `TryGet` each time, never assuming it still exists. Because IDs are never reused, a stale ID resolves to nothing, never to another entity.
- So a query keyed by an entity or feature ID is a `TryGet` that returns false once it's gone, such as `TryGetTile`. Queries that can't fail stay plain: global state, tile data by coordinate, and yes/no checks that already answer false for a gone entity, such as `IsLocked`. A game's own queries follow the same rule.

### Feature IDs

- A feature is anything in the world that loads and unloads: authored records such as NPCs, spawn zones, the player spawn, and later props and triggers, and features created at runtime, such as a spawn zone's mobs. Every loaded feature has a feature ID, and every entity belongs to exactly one feature, whose ID is in its `featureId` component.
- Feature IDs are unique across the world and compared ignoring case.
- **Typed IDs** are authored by hand, and use only letters, digits, `_` and `-`. Only a feature with a typed ID can be saved, so anything that must persist needs one.
- **Generated IDs** are for runtime features and for authored features left without a typed ID. They're shaped `<prefix>#<n>`, where each parent gives the prefix: an area its area ID, a spawn zone its feature ID, and the global parent `global`. So a log shows where a feature came from, and `#` keeps them apart from typed IDs. Only adding a feature or spawning an entity generates one. `n` comes from one counter on `WorldInstance`, so a generated ID is never reused, even across an unload, and a stale one resolves to nothing.

### Removing entities

- `Despawn` clears an entity from every component store through the manager's cleanup registry. A game adds its own stores to that registry.
- Only the parent of an entity's feature despawns it, by unloading that feature. See [Parents](#parents).

## Timing is in ticks

- One root game-loop behaviour drives all gameplay logic in integer ticks. Individual components don't run their own gameplay `Update()`.
- Movement durations and animation frames are measured in ticks, not `deltaTime`. This matches how `LPE.Animation` counts frames and keeps logic deterministic and testable.
- Scripted events (cutscenes, dialogue flow) are composed with `LPE` sequences, not Unity coroutines.

### Tick loop

- The game runs a fixed 60 ticks per second, from an accumulator of elapsed time. At most 4 ticks run in one frame, and extra time is dropped, keeping the fraction of a tick so the blend stays smooth.
- Pausing stops ticks from running.
- Sprites are drawn once per frame after any ticks have run. The view blends between the last two tick states, and nothing reads that back into logic.

### Movement timing

- Walk and run durations are data on each entity's definition. The starting values are 16 ticks per tile for walking and 8 for running.
- A step advances on the tick it starts. Consecutive steps then keep a constant rate: the old step finishes on one tick, and the next one is requested and starts on the following tick.
- A finished step clears to idle only in the following tick's movement phase, and only if no new step started.
- The walk animation continues across consecutive steps, and resets only after the entity goes idle.

## State and contexts

- `WorldInstance` owns all overworld state. Only the trusted root holds it; holding it means full authority.
- Systems receive contexts, never the instance. Each context is stateless and cached per type, and its `IPerm_*` markers define what it can do.
- Functions are extension methods constrained on a permission. They read or write state and keep it valid, with no gameplay policy. Systems own the logic.
- Helpers with no gameplay effect, such as random draws, are constrained only on `IWorldFunctionContext` and need no permission.
- Never cast a context to `IWorldFunctionContext`.
- Code outside the tick, such as menus, is plain code and doesn't use contexts.
- A context can hand out other contexts only through a function under one of its own permissions, and only to pass them to the code it drives, such as `CutsceneSystem` giving its steps their context. It never calls the other context's operations itself. Holding such a permission grants everything the handed-out contexts allow, so its doc comment says so.

## Phases

Each tick: Despawn → Spawn → Cutscene → Decision → Movement, then UI and render outside the phases.

- The despawn phase unloads areas and resolves removal requests, and the spawn phase loads areas and ticks spawn zones. See [Feature lifecycle](#feature-lifecycle).
- Despawning runs first, so tiles are free before anything loads or spawns onto them. A new mob decides on the tick it appears, and a removed one is gone before anything else runs.

- `PhaseExecutionManager` is deliberately simple and hard-coded. A game that needs different phases writes its own manager.
- Add a phase only for a new permission or a new queue between systems.
- No system may depend on another having already run.
- Within a phase, a piece of state is read or written, never both. Exceptions: staging into a local buffer and applying in a second pass, and state owned by one phase where each entity touches only its own.
- Systems communicate through command queues, and each queue defines its own merge rule.
- Systems hold no game state. Stateless singletons are allowed.

## Game extension

- **Phases and systems:** a game writes its own root and `PhaseExecutionManager`, calling the framework's systems alongside its own. The framework ships a default manager.
- **State:** a game has its own state class, held by its trusted root next to `WorldInstance`. Don't subclass `WorldInstance`, make it generic, or add an `object` slot to it.
- **Access:** a game defines a context interface that extends `IWorldFunctionContext` and adds its state. Game functions are extension methods constrained on that interface plus the game's own `IPerm_*` markers.
- **Framework isolation:** framework systems keep using their own contexts, so they can't touch game state.
- **Components:** a game's component stores live in its state class and go through the same `Register`.

## Movement

### Requests

- The player, NPC AI, and cutscenes submit the same request: a direction, a turn-only option, and a run option. Each entity gets one per tick, and the latest wins. Only idle entities and entities that just finished a step can make one.
- The movement phase resolves requests in one staged pass, in tie-break order: player first, then lowest y, then lowest x. It applies the facing first, then tries the step, so a blocked step still turns the entity.
- A step claims the target tile and releases the old one when it begins. An entity blocked by one that moves later in the pass retries next tick.
- There's one entity per tile, and every present entity occupies its tile. A game that needs more, such as flyers, keeps its own grid.
- A step is blocked if the target tile doesn't allow entry from that direction, or holds an entity. Only the target tile's bits are checked. Swaps are impossible, because each entity's target is still occupied.
- `step` stores a from tile, a to tile, a duration, and a visual style. Movement only advances it. A cutscene can start any distance with `ScriptedStep(...)`.
- A teleport ignores anything in the way, but lands on the nearest free tile if its destination is occupied.

### Player movement

- When idle, pressing a direction the player isn't facing turns them. If it's still held after 6 ticks, they walk. If they already face that way, they walk immediately.
- While walking, holding any direction starts the next step with no delay.
- Running is read when a step starts, so speed never changes mid-step.
- When several directions are held, the most recently pressed one wins.

## Hooks

- The movement phase writes failed moves to `failedMoves`: entity, direction, target tile, and whether a tile or an entity blocked it.
- The player's interact press writes to `interactAttempts`: entity, target tile, and any entity on it.
- Finished steps go to `stepsCompleted`.
- Any system in the next tick's cutscene phase can read these queues and react. There's nothing to register.

## World features

- Authored features derive from `WorldFeatureBehaviour`, one instance per feature or one manager for several. The bake step scans each area scene for them and stores their data classes in a `[SerializeReference]` list on the area's data asset, so records can hold asset references. They stay in the scene as inert authoring objects.
- Each `WorldFeatureType` is registered in a catalogue keyed by its data type, passing any dependencies to its constructor. The world data builds the catalogue from its optional `WorldFeatureTypesSO`, or from the built-in types without one, so the root and the Editor's load check get the same types. A game subclasses `WorldFeatureTypesSO` to add its own.
- When an area loads, each record's type loads its data. Local tiles convert to world tiles using the area's offset. See [Feature lifecycle](#feature-lifecycle).
- Startup adds every area's tiles and builds `featureId2area` from every area's records before any feature loads. Overlapping areas, duplicate area IDs, an unknown data type, and a record whose class is missing are errors naming the area. A duplicate type registration in the catalogue is an error naming both types.
- Entity placement uses this same path.

### Validation

- Each feature type's `Load` does its own basic checks and throws on bad data, naming the area. There are no separate `Validate` methods.
- A load-and-unload check validates the baked data: it loads area data into a scratch world, unloads it, and checks nothing is left but the player. It reports every error Load throws, and catches missed cleanup too. It runs on bake for the area just baked, and manually over the whole world from a menu command, mainly before builds and while testing. So broken data fails before play rather than when its area first loads.
- The check gets the feature type catalogue from the world data, as the root does.
- A record whose class is missing, such as after a rename, is one of the errors it reports.

## Feature lifecycle

### Loading and unloading

- Each area has a loaded flag on `WorldInstance`, separate from its active flag. They differ only while an unload is held.
- Loading a record makes a `LoadedFeature`, which remembers what it created, such as its entity or its tiles. Its `Unload` removes exactly that, and nothing else.
- `Load` reads the feature's save data in the same pass, so there's no load-then-restore step. Until saving is built, the save data is always empty.
- Each function that adds a feature's state has a matching remove function, used only by `Unload`.
- A global parent holds what never unloads. For now that's only the player's feature, which startup creates.
- Loaded features, `featureId2feature`, the generated ID counter, the loaded flags, the unload request queue, and `spawnZones` all live on `WorldInstance`. `FeatureLifecycleSystem` holds no state.

### The two phases

| Phase | Runs, in order | Context |
|---|---|---|
| Despawn | Unload areas whose active flag is off, unless unloads are held. Resolve removal requests. | `AreaUnloadingContext`, which hands parents a `FeatureUnloadContext` |
| Spawn | Load areas whose active flag is on and aren't loaded. Tick spawn zones. | `AreaLoadingContext`, which hands areas a `FeatureLoadContext`. Spawn zones tick with `FeatureLoadContext` |

- Loading and unloading are separate permissions, `IPerm_LoadFeatures` and `IPerm_UnloadFeatures`, so the spawn phase can't remove anything and the despawn phase can't create anything.
- Only the lifecycle's own contexts can set an area's loaded flag (`IPerm_MarkAreasLoaded`, `IPerm_MarkAreasUnloaded`) or take unload requests, so a feature loading or unloading can't change which areas count as loaded.

### Parents

- Features form a tree: every loaded feature has a parent, which is an area, the global parent, or another feature. An area is the parent of its loaded records, and a spawn zone of its mobs, each a small feature with its own generated ID. Unloading anything unloads everything under it.
- **Only the parent unloads.** Nothing else despawns an entity or unloads a feature, so it can't be removed twice. The parent decides what unloading a child means: a spawn zone despawns the mob and restarts its delay, an area marks the record's slot unloaded, and the global parent refuses the player. An area skips slots already unloaded.
- `featureId2feature` holds every loaded feature by ID. A feature is added when it loads and removed when it unloads. An entity's feature knows its entity, so finding a baked NPC's entity by ID goes through its feature.

### Requests

- Anything that wants something gone posts a request and never removes it directly. The despawn phase resolves requests and logs any that didn't remove anything.
- `RequestUnloadFeature(featureId)` is the only request. It finds the feature through `featureId2feature` and asks its parent to unload it. A feature that isn't loaded has nothing to unload.
- Removing an entity is a convenience over the same request: it reads the entity's `featureId` and requests that feature's unload.
- A removed baked feature comes back the next time its area loads, until saving or progress conditions say otherwise.

### Unload holds

- Cutscenes don't hold unloads by default, so a background cutscene that runs forever doesn't keep areas loaded.
- A cutscene that needs its areas kept, such as a door, asks with `b.HoldUnloads()`. The cutscene system releases the hold when the cutscene ends. Holds are a count on `WorldInstance`, and automatic unloads wait while it's above zero. Removal requests still resolve during a hold.
- Removing an entity, by unload or by request, fast forwards every cutscene that locks it to its end, then ends it and releases its locks. A feature's parent controls its lifetime, and a lock controls only behaviour, so a removal never waits for a cutscene. Fast forwarding leaves the world as the cutscene would, such as the screen faded back in. The cutscene system checks each running cutscene's locked entities at the start of its run.
- A cutscene can remove an entity it locks, such as an NPC that walks off and vanishes, and carry on playing normally. Only the other cutscenes that lock it fast forward.

## Saving

Not designed yet, beyond the shape features take:

- `LoadedFeature.Save(writer, detailed)` writes the feature's state. An area unload saves with `detailed` off, keeping only what must survive. A save game saves loaded features with `detailed` on, adding transient state such as position, facing, and AI state.
- Saved records are keyed by typed feature ID. Every feature whose `Save` writes something needs one.
- A parent saves its children's generated IDs in a detailed save, and restores them under the same IDs, so references to a saved mob still find it after a load.
- The generated ID counter is saved, so it never reissues an ID that a restored feature uses.
- The format, versioning, and when the player can save are open decisions.

## Ledges

- Ledges aren't in the raw tile data. A ledge tile is blocked from all directions, and a separate system owns a `tile2ledge` lookup, filled by `LedgeBehaviour` records.
- When a failed move matches a ledge's direction and the landing tile is free, the system plays a small cutscene using `ScriptedStep(...)`.

## Triggers, props, and interaction

- The movement phase also writes finished steps to `stepsCompleted`: entity, from tile, and to tile. A game can read this queue directly for its own mechanics.
- `TriggerBehaviour` is a world feature with a set of tiles and a cutscene. It fires when the player finishes a step on one of its tiles, or an NPC if the trigger allows it. Entities with the `scripted` lock never fire triggers. If its cutscene can't start, the trigger does nothing and can fire again later.
- Items aren't a framework concept. `PropBehaviour` is a world feature with a typed feature ID, a tile, an optional sprite, a blocking option, and an interact cutscene. Ground items, signs, and hidden items are all props, and inventory belongs to the game.
- Prop state stays in `WorldInstance`, in a `tile2prop` lookup, while its area is loaded. A blocking prop marks its tile blocked through the tile changes data, and unloading removes that change. Cutscenes can remove props with `RequestUnloadFeature`, and removal will be saved by its feature ID.
- `WorldView` draws props from state with pooled sprites in active areas, on the `Entity On Ground` layer.
- Framework systems read `interactAttempts` and start the interact cutscene for the entity or prop on the target tile. An entity takes priority over a non-blocking prop. The player can interact only when idle.

## NPC AI

- `EntityAI` has `Decide(ctx, self)`, and is stored in the `ai` component with its own state. A stateless `AISystem` runs it in the decision phase, skipping entities that are mid-step or locked.
- AI submits move requests directly. There's no action layer.
- NPC behaviour is hand-authored and predictable. An NPC with no `ai` component stands still. The framework ships `SpinAI` (random turning), `WanderAI` (random steps within a set of tiles), and `PatrolAI` (loop or ping-pong).
- A patrol is a list of points: a tile, an optional facing, and an optional wait. Two points on the same tile turn in place. Consecutive points must share a row or column, and anything else is a bake error.
- A blocked patrol waits and retries. If an NPC is out of line with its next point, it stands still and logs a warning, unless the opt-in `returnToRoute` option is on. A cutscene that moves an NPC is responsible for putting it back.
- Shipped AIs pause when their area is inactive, with an option to turn that off. Since loaded and active differ only during an unload hold, this option may no longer be needed. Keep it until that's confirmed.
- Randomness comes from a seeded generator on `WorldInstance`.
- An AI that needs game state uses the game's own component and system.

## Pathfinding

- A stateless A* utility in `GridWorld` searches tile data using `LPE.PriorityQueue`, with a node limit. Only cutscene `Walk(id, tile)` and `returnToRoute` use it.
- Paths ignore entities. `PathFollower` waits when an entity blocks it, and plans a new path after a set number of blocked ticks.
- Ledges are blocked tiles, and interiors aren't connected to outdoor tiles, so paths never use ledges or cross doors.

## Rendering

- `WorldView` reads state only through a read-only `RenderContext`, and never sees `WorldInstance`. The root calls it explicitly.
- `Tick()` runs once per tick: it adds and removes pooled sprites keyed by `EntityID`, and advances animations. `Render(alpha)` runs once per frame and only positions sprites.
- Sprite positions come from `step` (from, to, progress, plus `alpha`). The blend is worked out from the current step alone, treating the previous tick as `elapsed - 1`, so the view keeps no copy of the last tick. The follow camera uses the same calculation, so it can't drift from the sprite.
- Animation state comes from `step` and `facing`, not from position changes.
- Visuals come from each entity's definition. An entity with no visual gets a generated placeholder.
- A step's visual style is an optional SO reference with a clip and an arc height. Movement ignores it.
- Sorting layers, from bottom to top, are `Ground`, `Ground Doodad`, `Entity On Ground`, and `EDITOR OVERLAY`. Code uses the names in `SortingLayerNames`. Logic tilemaps use `EDITOR OVERLAY`, so they draw on top while being painted. An `Above` layer for things drawn over entities can be added when something needs it.
- `Entity On Ground` sorts by Y, using a custom axis on the 2D renderer. Entity sprites and tall tilemaps share it, with bottom pivots.

## Camera

- `WorldInstance` holds the current `ICameraController`. `GetTarget` runs once per tick, and active areas are measured from it. `GetViewPosition` runs once per frame and places the Unity camera.
- The framework ships two controllers: follow an entity, and look at a position. Both keep the target exactly centred. By default the camera follows the player, using the sprite's blended position.
- Camera effects are controllers that wrap another controller and change only `GetViewPosition`, so they can't affect active areas. A game adds its own controllers the same way.
- The cutscene context exposes `CameraFollow(entity)`, `CameraLookAt(position)`, and `CameraPan(tile, ticks)`, a helper sequence that sets the look-at position each tick.
- A cutscene locks the camera when it uses it, and doesn't start if it's already locked. It restores the controller it replaced when it ends.
- There's no clamping. Art handles the world's edge, with scenery painted past the walkable tiles, and a room smaller than the view shows background around it.
- The camera isn't saved. On load, it follows the player.
- View size lives in a world settings asset, because both logic and the camera need it.
- `CameraView` updates the Unity camera in `Render(alpha)`, after sprites, through `RenderContext`. Don't use Cinemachine.

## Cutscenes and dialogue

- Dialogue is a type of cutscene. Talking to an NPC plays a small cutscene, and the cutscene context exposes `PlayDialogue(...)` or similar.
- Cutscenes are LPE sequences, advanced once per tick in the cutscene phase, and they use the cutscene context to modify the world.
- Cutscenes are hard-coded, because most are one-offs. Each is a class implementing `ICutscene`, whose `Build(ctx, b)` adds its steps. It takes no parameters: its fields hold whatever it needs, such as entity or feature IDs, and they're fixed settings, never run state. There's no visual editor or data format for cutscenes.
- `RequestCutscene(cutscene)` is the only way to start one. Requesters never hold a builder: the cutscene system builds it in the cutscene phase with a read-only build context, so building can describe actions but not take them.
- There's no cutscene catalogue or string IDs. Baked content, such as NPC add-ons, triggers, and props, holds its `ICutscene` with `[SerializeReference]`, so the class can live in the game's assembly. A record whose class is missing is an error naming the area, caught by the load check and again when the area loads.
- Common cutscenes, such as door transitions and ledge hops, belong to their own systems, which create their `ICutscene` directly. Simple NPC talk and signs belong to a talk system, which plays the text in an NPC's `dialogue` component or on a prop.
- `CutsceneBuilder` is a thin layer over LPE sequences, with linear and parallel blocks. Instant steps run with no gap between them. A game adds steps as extension methods, or passes any `ISequence`.
- `b.Extend(...)` runs a function when the steps before it finish, and that function adds more steps using up-to-date state. Decisions are plain `if`s, not `BranchSequence`. Its reads are `TryGet`s, so it handles an entity that's been removed.
- A cutscene can be fast forwarded to its end within one tick, through LPE's `ISequence.FastForward()`. Every step reaches its end state at once: a walk teleports to its destination, a fade jumps to its target, and a dialogue is skipped with its cancel choice. A step that waits on something outside the tick overrides `FastForward` to skip the wait. An `Extend` that keeps adding another `Extend` stops at a fixed depth with an error, so an endless cutscene can't hang. Removals use it today, and skippable cutscenes can use it later.
- The builder records the entities its steps act on, and the camera if used, and `b.Lock(id)` adds others up front. If any is already locked, the cutscene is dropped. Otherwise the cutscene system locks them, advances the cutscene once per tick from `WorldInstance`'s active list, and releases them when it finishes. An extender acting on an unlocked entity is an error naming the cutscene.
- `PlayDialogue` posts a request to state on `WorldInstance`. The text box reads it outside the phases and reports back when it's done.
- Player-facing text lives in `DialogueSO` assets, and speaker names in `SpeakerSO` assets, never in code. Only the text box reads lines and names from them, so a game can add localization in one place. The framework has no localization system.
- `PlayDialogue` locks the player, so only one dialogue shows at a time.
- A cutscene locks the entities it uses when it starts, and doesn't start if one is already locked. Decision systems skip locked entities, and movement keeps running. Several cutscenes can run at once.
- The framework has no world lock. To freeze the world, a game's system sets a flag in its own state, and its root stops ticking the world.
- The dialogue text box and its input run outside the phases. The only thing they change in the world is marking the posted dialogue finished.
- `Walk(id, direction, count)` follows exact steps and is the usual choice for hand-authored walks. `Walk(id, tile)` pathfinds. A walk blocked for too many ticks times out and teleports the entity to its destination. If no path exists, it teleports immediately and logs a warning. Other stuck cases aren't solved yet: watch for them and raise them when they come up.

## Player input

- Unity input is stored on `WorldInstance`, and the player input system reads it during the decision phase through a permission.
- The root maps `Player/Move` to four held directions, where a stick counts past 0.5 on an axis, and `Player/Sprint` to run.
- Button presses stay buffered for 6 ticks, or until a tick consumes them. Held directions aren't buffered: a tick reads their current state.

## Logic is plain C#

- Game logic and state live in plain C# classes that can be tested in EditMode without a scene.
- MonoBehaviours are thin gateways: they handle transforms, rendering, input, audio, and scene references, not rules.
- Definitions and tuning data are ScriptableObjects. Runtime state is never written back to them.
- Pass dependencies explicitly. Avoid static or singleton game state, since it couples systems and leaks between tests. Stateless singletons are fine.
- Save data is kept separate from runtime objects and must not reference scene objects.

## Scope

**In scope:** grid movement and collision, tile properties, world areas and streaming, camera, NPCs and interaction, dialogue, scripted events, player and world state, saving.

**Out of scope unless I ask:** battles, creature collection, multiplayer, procedural generation. Don't add hooks for them either.

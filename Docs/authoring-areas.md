# Authoring areas

How to build an area scene, what the bake produces, and what the test world contains. The design rules are in [architecture.md](../.claude/rules/architecture.md#authoring) and [World features](../.claude/rules/architecture.md#world-features).

Code: `GridWorld/Authoring/`, `World/`, `Features/`, `Editor/`, and `Game/Editor/CreateTestWorld.cs`.

## Data assets

| Asset | Holds | Made by |
|---|---|---|
| `WorldDataSO` | World settings, the tile property table, an optional feature types asset, and the list of areas | You. The bake adds areas |
| `WorldFeatureTypesSO` | Which feature types the catalogue registers. Optional: a world without one uses the built-in types | A game, through its own subclass. See [Adding a world feature type](#adding-a-world-feature-type) |
| `WorldSettingsSO` | View size in tiles (15×11), activate margin (4), deactivate margin (8) | You |
| `TilePropertyTableSO` | Per tile asset: four enter checkboxes and 8 game bits | You |
| `AreaDataSO` | One area's ID, scene path, bounds, offset, interior flag, tiles, and feature records | You create it empty. Only the bake writes it |
| `EntityDefinitionSO` | Walk and run ticks per tile (16 and 8) | You |

All of them except `WorldFeatureTypesSO` are under **Create → Grid World**.

## Making an area scene

Use the **New Area** window. It opens from:

- **Grid World → New Area…**, with nothing filled in.
- The **New Area…** button on a `WorldDataSO`, which fills in the world, folders beside its last area, and bounds to the right of that area.
- The **New Neighbour** buttons (Left, Right, Up, Down) on an `AreaBehaviour`, which fill in its world and folders, and bounds of the same size touching that side.

Fill in the ID. The scene and data names follow it (`Area_<id>`, `AreaData_<id>`) until you edit them. Tick **Interior** for a building, cave, or upper floor: it moves the bounds to (0,0), and interior bounds may overlap other areas, since the bake places them. **Create** is disabled, with a message, while the ID is empty or taken, the bounds overlap an area (outdoor only), a folder is missing, or a file already exists.

**Create** makes the scene, with a `Grid` and filled-in `AreaBehaviour`, and three tilemaps: `Ground` on the Ground sorting layer, `Doodads` on Ground Doodad, and `Logic` on EDITOR OVERLAY, with `LogicLayerBehaviour` and its renderer off. It creates the `AreaDataSO`, saves the scene so it bakes into the world's list, and leaves it open. **Open additively** keeps the current scenes open; it can't be used while an untitled scene is open. Without it, you're asked to save changed scenes first.

Code: `Editor/NewAreaWindow`, `NewAreaCreator`, `NewAreaRules`, and the `WorldDataSO` and `AreaBehaviour` inspectors.

Then:

1. Paint art on `Ground`, `Doodads`, or other tilemaps, which the bake ignores.
2. Paint the `Logic` tilemap, turning its renderer on while painting. Every walkable tile must be painted, since unpainted tiles are blocked. Add more logic layers if needed; where they overlap, the one drawn on top wins, by sorting layer and then order in layer.
3. Add every tile used on a logic layer to the tile property table.
4. Add world features, such as a `PlayerSpawnBehaviour` with a definition and facing. A world needs exactly one player spawn.
5. Save the scene. Saving bakes it.

Bounds are in tile coordinates, and the cyan gizmo shows them. Outdoor areas use real world positions, and touching areas share an edge. Interiors are authored at (0,0), and their `AreaBehaviour` has no New Neighbour buttons. Connect areas that don't touch with [doors](doors.md). To change an area's ID, data asset, or bounds later, edit its `AreaBehaviour` and save.

## Deleting an area

Choose **Delete Area…** from the three-dot menu on the area's `AreaBehaviour`, then click **Delete**. Only clicking **Delete** deletes: Enter and Esc pick **Cancel** and **Keep Area**. Unity's Undo can't bring the area back.

It removes the area from every `WorldDataSO` that lists it and the scene from the build's scene list, closes the scene without saving, and moves the scene and the `AreaDataSO` to the Recycle Bin. If the scene was the only one open, an empty scene replaces it.

It refuses, with a message, in Play mode, with more than one object selected, for a scene that's never been saved, for an area with no data asset, and when the data asset's scene path doesn't match the scene. If the scene has moved, saving it fixes the path.

It doesn't check for the player spawn, so check whether the area holds it first. Neighbouring areas are left with a blocked edge where they touched it.

To restore an area, put both files and their `.meta` files back from the Recycle Bin, then open and save the scene, which bakes it back into the lists.

Code: `Editor/AreaDeleter`.

## The Authoring window

**Grid World → Authoring** lists the text files in `Maps/`: specs, edit files, asset files, and dialogue files. Each world data asset is a foldout, with its areas inside. A spec or edit file sits under the area its `id:` or `area:` header names, in the world its `world:` header names. A spec for an area that doesn't exist yet shows under a "not built" entry with a **Build** button. Asset files and dialogue files have their own sections, asset files first, since dialogues name speakers. A file whose header is missing or names an unknown world or area goes under "Files that can't go under an area", with its error.

- **Each area** shows its tags (not built, interior, open) and the buttons **Select** (when its scene is open), **Open**, and **Preview** (when `Maps/previews/` has its PNG).
- **Each file** has **Build**, **Apply**, or **Import**, which runs the same checks and confirm dialog described below, plus **Edit** (opens it in your text editor) and **Show** (in the file browser). A file whose text has errors shows the first one in a red box under its row.
- **The toolbar** has **Refresh**, **Check Changes**, **Bake All**, **Check World Loading**, **Export All Previews**, and **Show Maps Folder**. The window also refreshes when it gets focus.
- **The filter bar** has a search box, which matches area IDs and file names, and two toggles: **Only areas with files**, on by default, and **Only pending**.

**Check Changes** works out what every file would do, without changing anything: it runs each command up to its confirm dialog, then cancels. Each closed area scene is opened once for all of its files and closed again. Each row then shows a status: up to date in green, changes in yellow, conflicts and errors in red, and skipped in grey. Hover it for the details. A failed check shows its first error under the row and logs every error to the Console. After **Build**, **Apply**, or **Import**, a file that was checked is checked again.

- A check is kept with the file's write time, so editing the file shows "file changed since check". Changes made by hand in a scene aren't noticed, which is why the toolbar shows when the last check ran.
- **Only pending** hides files a check found up to date. Unchecked files, out-of-date checks, files with errors, and specs for areas not built yet always show.
- While an untitled scene is open, the window shows a notice. Spec and edit files whose scene is closed are skipped, because Unity can't open a scene beside an untitled one. Asset files, dialogue files, and areas whose scene is already open are checked as usual.
- Checking an edit file that attaches components, on a scene that's already open, marks the scene changed, the same as cancelling **Apply**.

Code: `Editor/AuthoringWindow`, `AuthoringWindow.Checks`, `AuthoringIndex`, `AuthoringWorld`, `AuthoringArea`, `AuthoringFile`, `AuthoringFileKind`, `AuthoringFilter`, `AuthoringCheck`, `AuthoringCheckState`, and the `Check` methods on `MapSpecCommands`, `FeatureEditCommands`, `AssetFileImportCommands`, and `DialogueImportCommands`.

## Drafting areas from specs

> **Who uses the text tools:** map specs, legends, feature edit files, and `mapread.py` are Claude's authoring path, not the developer's. The developer authors in the Editor and doesn't write or change specs or edit files by hand. Claude writes them, and the developer runs it from the [Authoring window](#the-authoring-window), reviews the result in the Editor, and saves. Keep their formats easy for Claude to read and write, and don't spend effort making them comfortable to hand-edit.

A text spec describes an area as ASCII grids. One Editor command builds a new area from a spec as a painted, baked scene to polish by hand, and another applies an edited spec to an existing area, painting only the cells that changed. The scene stays the source of truth: export a fresh spec from it before editing, since hand edits since the last export would otherwise be overwritten.

Files live in `Maps/` at the repo root, outside `Assets/`, so Unity doesn't import them:

| Path | Holds |
|---|---|
| `Maps/legends/<name>.json` | A theme's legend, reused across areas |
| `Maps/areas/<id>.txt` | One area's spec |
| `Maps/previews/` | Exported PNGs. Gitignored |

### Legends

A legend lists tilemap layers bottom to top, then one entry per character. Tiles are asset paths.

```json
{
    "layers": [ { "name": "Ground", "sortingLayer": "Ground" },
                { "name": "Trees",  "sortingLayer": "Entity On Ground" } ],
    "entries": [
        { "symbol": "g", "layer": "Ground", "tile": "Assets/.../Grass Tile.asset", "logic": "Assets/.../GroundA.asset" },
        { "symbol": "T", "layer": "Trees",  "tile": "Assets/.../Trees_0.asset",   "logic": "Assets/.../Wall.asset",
          "footprint": { "x": 0, "y": 0, "width": 2, "height": 1 } } ]
}
```

- `symbol` is one character, unique in the legend. `.`, `?`, `#` and `[` are reserved.
- `logic` is optional. The Logic layer is filled from it: each cell takes the logic tile of the topmost layer whose entry covers it, so a tree over grass blocks. A cell no entry covers stays unpainted, so it's blocked. Logic tiles still need to be in the tile property table.
- `footprint` is optional, measured from the painted cell, for art that covers more than one tile. Without it, logic covers just the painted cell. Footprint cells outside the bounds are dropped.
- `Logic` can't be a legend layer name.
- Two entries can share a tile, for example the same art with different logic. A cell the spec writes uses its own symbol's entry. When applying, other cells are matched to an entry by tile, which takes the first entry listed.

`grassland.json` covers the `SAMPLE` tiles. Its trees are 2×2 sprites drawn up and right from the painted cell, with a 2×1 footprint so the player can walk behind the upper canopy.

### Specs

```
# Comments start with '#'.
id: trial_meadow
world: Assets/8. Data/Manual Test/Manual WorldData.asset
bounds: 0 16 24 10
legend: grassland
[Ground]
gggg====
gggg==gg
[Trees]
T.......
........
```

- `bounds` is x, y, width, height in the scene's tiles, as on the `AreaBehaviour`. An outdoor area's match its world tiles. `sceneFolder:` and `dataFolder:` are optional; by default they follow the New Area window.
- `interior: true` makes the area an [interior](#interiors), authored at its own origin, so its bounds usually start at `0 0` and may overlap outdoor areas. Without it, the area is outdoor. See `Maps/areas/TEST_cabin.txt`.
- Each `[Layer]` grid has one row per tile of height and one character per tile of width. The top row is the highest y. `.` leaves a cell empty.
- A symbol must belong to the layer it's used in. A `[Logic]` section isn't allowed.
- `region: x y width height` is optional, and only for applying. The grids then cover just that rectangle, which must lie inside the bounds.
- `?` keeps a cell as it is. It's only for applying, too.

### Building and previewing

**Build**, on a spec's row in the [Authoring window](#the-authoring-window), checks the spec and lists every problem with its file and line. If it's valid, it creates the area as the New Area window does, opening it additively unless an untitled scene is open. It then gives each spec layer a tilemap on the legend's sorting layer, including the ones New Area made, paints every layer and the Logic layer, and saves, which bakes. Painting works the same way as applying, compared against the empty area. Tilemaps on `Entity On Ground` sort tile by tile. To rebuild an area from its spec, delete it first.

**Export Preview** in the `AreaBehaviour` three-dot menu, or **Grid World → Export All Area Previews**, writes two PNGs to `Maps/previews/`:

- `<id>.png` draws the bounds through a camera, at the sprites' pixels per unit. Other loaded scenes show where their art overlaps.
- `<id>_logic.png` adds a tile grid, with blocked tiles in red and partly blocked ones in yellow. It reads the baked data, so it shows the scene as of its last save.

Export All opens each area scene additively and closes it again. It can't run while an untitled scene is open.

### Editing existing areas

1. Export the area's current spec with `py Tools/mapread.py spec <id>`. It writes `Maps/areas/<id>.txt`, and a legend if the area needs one.
2. Edit the grids. Use `?` for cells to leave alone, and `region` to edit only part of a large area.
3. Press **Apply** on the spec's row in the [Authoring window](#the-authoring-window).

Applying refuses a spec whose area doesn't exist, whose bounds differ from the area's local bounds, whose `interior:` header doesn't match the area, or whose area scene can't be read: no logic layer, a tilemap away from the origin, or two tilemaps with the same name. It opens the scene additively if it isn't open, which it can't do while an untitled scene is open.

It compares each cell with the scene, and lists the changes per layer, with any warnings, before you confirm. If nothing differs, it says so. On **Apply**, it paints the changes as one Undo step and marks the scene changed without saving it, so check the result before saving bakes it. Cancelling closes a scene it opened.

Logic is redone only for affected cells: changed cells, plus the footprints of their old and new art. For each one:

- If the legend gives it a logic tile, it's painted.
- If no art is left in the cell, its logic is cleared.
- If art is left but no entry has logic, its logic is kept, with a warning.
- If its logic already differed from what the legend gave before the edit, it was painted by hand. It's kept, with a warning.

Unchanged cells keep their logic, so hand-painted logic elsewhere is never touched.

### Exporting specs

`py Tools/mapread.py spec <id>` writes a spec from an area's scene. It works for areas made by hand, too.

- **Legend:** it uses `--legend NAME`, then the `legend:` header of an existing spec, then none. Tiles the legend lacks are added to a copy named `<id>.json`, or to the legend itself with `--write-legend`. With no legend, it makes `<id>.json` from the scene.
- **New symbols** come from the tile's name where possible, assigned bottom layer first and most-used tiles first.
- **New logic:** a tile gets the logic tile under a strict majority of its cells, checked top layer first. Cells a higher layer already covers aren't counted. Art that covers more than one tile gets a footprint hint as a warning, to check by hand.
- **The spec** uses the area's local bounds, and writes `interior: true` for an interior. It keeps an existing spec's opening comments, and adds the Logic grid as comments for reference. `--region X Y W H` writes only that rectangle. Cells it can't name, such as tiles from outside the project, are written as `?`. It notes how many tiles lie outside the bounds.

### Reading the world from Python

`Tools/mapread.py` reads the project's text assets without the Editor, and never writes them. Only `spec`, `dialogue --write`, and `assets --write` write files, and only under `Maps/`. It needs only Python's standard library. Run it with `py`:

| Command | Prints |
|---|---|
| `overview` | Every world's areas with IDs and bounds, and an ASCII map of the outdoor ones. Interiors are marked, with where the bake placed them |
| `area <id> [--legend NAME]` | Each tilemap in an area's scene as an ASCII grid |
| `edges --bounds X Y W H [--depth N] [--legend NAME]` | The strips of neighbouring outdoor areas along proposed bounds, three tiles deep by default, and any overlap. Interiors are ignored |
| `tiles <folder>` | Tile assets in a folder, with their type and path |
| `spec <id> [--legend NAME] [--write-legend] [--region X Y W H]` | Writes an area's spec, and a legend if needed. See [Exporting specs](#exporting-specs) |
| `features <id>` | An area's identified features, with their tiles, components, and fields. See [Reading features](#reading-features) |
| `dialogue <asset or folder> [--write NAME]` | Dialogue assets in the dialogue file format. See [Writing dialogue from text](#writing-dialogue-from-text) |
| `assets <asset or folder> [--write NAME]` | Entity definitions, speakers, and progress keys in the asset file format. See [Writing assets from text](#writing-assets-from-text) |

Bounds and tiles are always local, as in the scene, so an interior reads at its own origin. Grids use the legend's symbols where it has them, and made-up letters with a key for other tiles. The reader assumes tilemaps sit at the area's origin, and skips tiles placed through prefabs.

### Extending specs

Building and applying share one pipeline, so new spec content is added once and both commands get it:

1. **Parse** in `MapSpecParser`: a header key, or a section, plus checks against the legend that don't need assets.
2. **Check** in `MapSpecChecks.Find`, which takes a `MapSpecMode`. Rules that only one mode allows go under that mode, as `region:` and `?` do for applying. Asset checks go here too.
3. **Read the scene** in `MapSpecApplier.Snapshot`, into `MapAreaSnapshot`.
4. **Compare** in `MapSpecDiff.Compute`, adding to `MapSpecChanges`. A new area compares against an empty snapshot.
5. **Paint** in `MapSpecApplier.Paint`, which Build calls directly and `Commit` calls with Undo.

`MapSpecApplier.Prepare` runs steps 2 to 4 for an existing area, and returns a `MapSpecApplyPlan` to pass to `Commit` or `Cancel`. The menu only picks the file and shows the dialogs. If the format changes, update `Tools/mapread.py` to match. `MapSpecFilesTests` reads every committed spec and legend, so a mismatch shows up as a failed test.

Code: `Editor/MapSpecParser`, `MapSpecChecks`, `MapSpecMode`, `MapSpecLayout`, `MapLogicCover`, `MapSpecBuilder`, `MapSpecDiff`, `MapSpecApplier`, `MapSpecApplyPlan`, `MapAreaSnapshot`, `MapSpecCommands`, `AreaPreviewExporter`, and `Tools/mapread.py`.

## Making a world

1. Create a `WorldSettingsSO`, a `TilePropertyTableSO`, an `EntityDefinitionSO` for the player, and a `WorldDataSO` that references the settings and table.
2. Add areas with the New Area window.
3. Make a main scene with a camera and a `WorldRootBehaviour`, setting `worldData`, `viewCamera`, `moveAction` (`Player/Move`), and `runAction` (`Player/Sprint`). Don't add area scenes to it; they stream in. A root with no world data, or world data with no settings, logs an error and doesn't start.
4. Open the main scene alone and press Play.

## The bake

Runs when an area scene is saved, from **Grid World → Bake All**, and before every build. A failed bake before a build stops the build.

It:

- Writes one `ushort` per tile in the bounds, from the topmost logic layer's tile. An unpainted tile is 0, so it's blocked.
- Calls `Bake` on every `WorldFeatureBehaviour` in the scene, and stores their records in the area data.
- Adds the area to the world data's list, and the scene to the build's scene list.
- Checks the whole world for duplicate area IDs, overlaps, and duplicate feature IDs.
- Runs the load check on the area just baked: see [The load check](#the-load-check).

| Problem | Result |
|---|---|
| Scene not saved yet, no ID, missing data asset, or empty bounds | Error, no bake |
| World data has no tile property table | Error, no bake |
| More than one `AreaBehaviour` in the scene | Error, no bake |
| No logic layers | Warning; every tile bakes as blocked |
| A tile missing from the table | Warning naming the tile; it bakes as blocked |
| Duplicate area IDs or overlapping areas | Error naming both areas |
| A feature's own problem, such as a spawn with no definition | Error from the feature |
| A feature with no ID | Warning naming it; it still bakes |
| Two features in the scene with the same ID, or an ID with characters that aren't allowed | Error naming them, no bake |
| A feature ID also used in another area | Error naming both areas |
| A record that fails to load, or something left behind after its area unloads | Error naming the area and record; the bake fails |
| A bad load condition, or a load condition on the player spawn | Error naming the area and record, from the load check; the bake fails |

### The load check

`WorldLoadCheck`, in the Editor assembly, catches bad baked data before play. For one area it builds a scratch world with every area's tiles, so a door into another area can be checked, then:

1. Loads the area's records that load with the world, such as the player spawn, with `WorldStartup.LoadGlobalFeatures`, as startup does. An error there, including a load condition on one of these records, is reported and stops the check.
2. Loads the area's other records one at a time through the catalogue from `BuildFeatureCatalogue()`, ignoring [load conditions](#load-conditions) so features that load only later in the game are checked too, and reports every error a feature type's `Load` throws, naming the area, the record's index, its type, and its ID. A missing record class, an unregistered type, and a bad load condition are reported the same way.
3. If every record loaded, unloads the area with `LoadedArea.UnloadAll`, and reports anything left besides the player: loaded features, entities, trigger and interaction tiles, and spawn zones. That catches a feature that forgets to remove what it added. After a load error it skips this step, since a half-loaded record would show up as leftovers.

`CheckArea(areas, areaId, catalogue)` and `CheckWorld(areas, catalogue)` return the errors as a list, so tests can call them. The bake runs `CheckArea` for the area it baked, and **Grid World → Check World Loading** runs `CheckWorld` over every world data asset, then checks every `ProgressKeySO` in the project with `ProgressKeyChecks`, logging each error, or a success message if there are none. Startup doesn't run it.

### Interiors

An area with **Interior** ticked on its `AreaBehaviour` bakes as an interior. Outdoor areas bake with an offset of 0. After each bake, before the world check, `AreaBaker.PlaceInteriors` recomputes every interior's offset with `InteriorLayout`, and saves the ones that changed:

- Interiors go in one row below the outdoor areas, sorted by area ID, with their top edges lined up and starting at the outdoor areas' left edge. With no outdoor areas, the row hangs below (0,0).
- The gap above the row and between interiors is `InteriorLayout.GapFor(settings)`: the larger side of the view plus the deactivate margin, 23 tiles by default. So an interior never activates an outdoor area or another interior.

Adding an interior can move the ones sorted after it. That's safe, because doors and saves store an area ID and a local tile, never a world tile. In play, the scene loader moves an interior's scene to its offset: see [Scene streaming](world-and-areas.md#scene-streaming).

## Feature IDs

NPCs, spawn zones, and the player spawn each have an **ID** field. Feature edits find a feature by it, and saves and cutscenes will too, so moving, renaming, or regrouping its object doesn't lose it.

- An ID is unique across the whole world, not just its area, and comparisons ignore case, so `Guard_1` and `guard_1` clash.
- It uses only ASCII letters, digits, `_` and `-`.
- Nothing names features automatically. New components start with no ID, and so do components saved before IDs existed.

Problems are reported everywhere you'd look:

| Where | No ID | Duplicate or bad ID |
|---|---|---|
| Inspector | Yellow box | Red box naming the other feature and its area |
| Scene view | Red square and "(no ID)" label | Red square and label. Every other feature shows its ID in white |
| Bake | Warning | Error. A clash inside the area stops it baking; a clash with another area is logged |
| Startup | Nothing | Throws, naming both areas |

The checks cover the open scenes and the baked data of every other area in the same world, so a clash with an area whose scene is closed still shows. Ctrl+D and copy-paste copy the ID, so duplicating a feature always makes a clash to fix.

### Fixing IDs

**Grid World → Fix Feature IDs**, or the button in either Inspector box, opens a window with two tabs. Every change is an Undo step, and the window never saves a scene.

**Problems** steps through clashes, then bad formats, then missing IDs, with **Prev** and **Next**.

- **A clash** shows every feature sharing the ID. Choose the one that **Keeps** the ID, then edit the others' **New ID** fields, which start as the shared ID. Each is checked against the kept ID, the group's other new IDs, and every other feature. **Apply** renames them all in one Undo step. A feature whose scene isn't open has an **Open Scene** button; it can keep the ID without opening.
- **A missing or bad ID** shows the one feature, selected and framed in the Scene view. Type an ID, then press **Set ID** or Enter.

**All Features** lists every feature in the open scenes, with its status, ID, kind, name, area, and tile.

- Click a row to select and frame it, and use the Up and Down arrows to walk through them.
- Double-click an ID to edit it in place. Enter sets it, and Escape cancels.
- Filter with the search box, which matches IDs and names, and **Problems only**. Sort by area, kind, ID, or name.
- **Show unopened areas** adds the baked features of areas whose scenes are closed, greyed out with an **Open Scene** button.

### Load conditions

Every feature with an ID field also has an optional **Load When**. While it doesn't hold, the feature doesn't load with its area, and it's checked again each time the area loads. See [Load conditions](world-and-areas.md#load-conditions) for the classes and when they're read.

- The field has a dropdown of condition classes (`ProgressConditionPicker`), and so does each entry in an **All** or **Any** list. **At Least** takes a progress key and a value, 1 by default.
- The bake copies the condition onto the record with `ProgressConditionCopy`, so the scene and the baked asset never share one instance.
- The player spawn loads with the world, so a condition on it is a load check error.
- A **Progress Key** asset (*Create → Grid World → Progress Key*) shows a red box in its Inspector when its ID is badly formed or another key has it, since two keys with one ID would share a value. **Check World Loading** reports the same for every key in the project.
- `mapread.py features` prints conditions like any `[SerializeReference]` field, and feature edit files set them with `set`. See [Conditions and talk variants](#editing-features-from-text).

### Reading features

`py Tools/mapread.py features <id>` lists an area's identified features in hierarchy order, including inactive ones, as the bake does:

```
NPC  Test-A_B
  object  "GameObject (1)"
  tile    9 6
  NpcBehaviour
    definition  "Assets/5. Scriptable Objects/test.asset"
    facing      right
  WanderAIBehaviour
    pauseWhenAreaInactive  true
    regionSpace            Relative
    region                 -1 -3 5 5   (area 8 3 5 5)
    minWaitTicks           30
    maxWaitTicks           120
```

- **Tile:** area-local, the floor of the object's world position, worked out through its parents' position, rotation, and scale. This matches the bake for a grid with 1x1 cells.
- **Components:** the feature's own component first, then every other component on the object whose script is in `2. Scripts`. Each field is printed under its SerializedProperty path, such as `points[1].tile` or `points.size`.
- **Values:** enums print by name, read from the C# source. Asset references print as paths, `none`, or `missing <guid>`. Vectors and rects print as plain numbers. Fields stored relative to the feature, a relative wander or zone region and patrol points, also show their area tiles in brackets. A field the scene was saved without shows as "(not saved yet, so its default)".
- **Cutscenes**, and any other `[SerializeReference]` field, print their class, then the class's fields under the field's path, or `none` when empty. Load conditions and talk variants print the same way:
  ```
  InteractTileBehaviour
    size               1 1
    cutscene           ShowDialogueCutscene
    cutscene.dialogue  "Assets/8. Data/Test/TEST_Dialogue_Sign.asset"
  ```
- **Flags**, on lines starting with `!`: a missing ID, a bad format, a clash in the area or with another area in the same world, and an inactive object. Disabled components are marked too.

Any component deriving from `IdentifiedFeatureBehaviour` is listed, so new feature types need no change to the reader. It skips prefab instances and warns when a scene has any.

Code: `Features/FeatureIds`, `IdentifiedFeatureBehaviour`, `IdentifiedFeatureData`, and `Editor/FeatureIdChecks`, `FeatureIdIndex`, `FeatureIdInspector`, `FeatureIdGizmos`, `FeatureIdWindow`. The reader is in `Tools/mapread.py`.

### Editing features from text

An edit file changes one area's features by ID. Like specs, edit files are written by Claude, not by hand: see [Who uses the text tools](#drafting-areas-from-specs). Files go in `Maps/edits/`, and **Apply** on a file's row in the [Authoring window](#the-authoring-window) applies it:

```
area: test_a
world: Assets/8. Data/Manual Test/Manual WorldData.asset
move    guard_1  from 12 5   to 12 6
face    guard_1  from down   to left
set     guard_1  PatrolAIBehaviour.points[1].tile  from 0 3  to 0 4
set     guard_1  PatrolAIBehaviour.points.size     from 2    to 3
remove  mob_old  at 4 3
```

| Edit | Changes |
|---|---|
| `move <ID> from <x> <y> to <x> <y>` | Puts the object at the centre of the new tile, keeping its z |
| `face <ID> from <dir> to <dir>` | The feature's `facing`. `none` isn't allowed |
| `set <ID> <Component>.<field> from <value> to <value>` | Any serialized field on a component in `2. Scripts`, by the path `features` prints |
| `remove <ID> at <x> <y>` | Deletes the object |
| `add <ID> <Component> at <x> <y>` | Creates a feature object, named after the ID, at the centre of the tile under the area's root object |
| `attach <ID> <Component>` | Adds an add-on component to the feature's object |
| `detach <ID> <Component>` | Removes an add-on component |
| `set <ID> <Component>.<field> to <value>` | The same as `set`, for a component the file added earlier |

Tiles are scene tiles, as `features` prints them. `#` starts a comment line, and "double quotes" hold a value with spaces, such as an asset path, or the word `to` as a value.

**Values** use the text `features` prints: whole numbers and decimals, `true` or `false`, enum names, vectors and rects as numbers separated by spaces, colours as `r g b a` from 0 to 1 (alpha can be left out), and asset references as a path or `none`. A sub-asset, such as one sprite cut from a sheet, is `path#Name`. A path alone also works when only one object there fits the field, such as a texture imported as one sprite. A list is changed through `.size` or one element, and a struct through one of its fields. Unity's own `m_` fields and the feature's `id` can't be set; rename IDs in the Fix Feature IDs window.

**Cutscenes** and other `[SerializeReference]` fields:

```
set  TEST_a_dance_wall  InteractTileBehaviour.cutscene           from TestDanceCutscene  to ShowDialogueCutscene
set  TEST_a_dance_wall  InteractTileBehaviour.cutscene.dialogue  from none  to "Assets/8. Data/Test/TEST_Dialogue_Sign.asset"
```

- A field inside one is set by its path, such as `cutscene.dialogue`. If the field holds `none`, or a class without that field, the conflict says what it holds.
- Setting the field itself changes its class, or clears it with `none`. The new instance starts with its class's defaults, so set its fields after the class change. Setting a field and then changing the class in the same file is a conflict.
- A class is named as `features` prints it, or as `Namespace.Class` when two usable classes share a short name. It must fit the field's type, be `[Serializable]` and not abstract, and have a parameterless constructor, the same classes the Inspector's pickers offer (`SerializeReferenceTypes`).

**Conditions and talk variants** are `[SerializeReference]` fields too, so they use the same edits:

```
set  TEST_a_spinner NpcBehaviour.loadWhen                from none  to ProgressNot
set  TEST_a_spinner NpcBehaviour.loadWhen.condition      from none  to ProgressAtLeast
set  TEST_a_spinner NpcBehaviour.loadWhen.condition.key  from none  to "Assets/8. Data/Test/TEST_Key_MetElder.asset"
set  TEST_a_talker  NpcTalkBehaviour.variants.size         from 1     to 2
set  TEST_a_talker  NpcTalkBehaviour.variants[1].when.key  from "Assets/8. Data/Test/TEST_Key_MetElder.asset"  to "Assets/8. Data/Test/TEST_Key_TriggerSeen.asset"
set  TEST_a_talker  NpcTalkBehaviour.variants[1].dialogue  from "Assets/8. Data/Test/TEST_Dialogue_Talker_MetElder.asset"  to "Assets/8. Data/Test/TEST_Dialogue_Sign.asset"
```

- A class just set starts with its defaults, so the `from` of its fields is the default: `none` for a key or nested condition, and `1` for `n`.
- Clear a condition by setting the field to `none`, and remove talk variants by lowering `variants.size`. Only the last element can be dropped this way.
- A new talk variant starts as a copy of the last one, but with its own condition instance: growing a list gives each `[SerializeReference]` value inside a new element a deep copy, so editing it never changes the element above. A new element of a list that holds conditions directly, such as an `All`'s `conditions`, starts as `none`.

**Adding features:**

```
add     TEST_a_guard  NpcBehaviour  at 3 7
set     TEST_a_guard  NpcBehaviour.definition  to "Assets/8. Data/Test/TEST_Guard.asset"
attach  TEST_a_guard  WanderAIBehaviour
set     TEST_a_guard  WanderAIBehaviour.minWaitTicks  to 10
detach  TEST_a_spinner  SpinAIBehaviour
```

- `add` takes any non-abstract `IdentifiedFeatureBehaviour` from `2. Scripts`, by short or full class name, and sets its ID. Adding the component runs its `Reset`, so it starts with the Inspector's defaults, such as a 5×5 wander region. The ID must not be used anywhere in the world.
- `attach` takes only add-ons: components whose `[RequireComponent]` names a feature type, such as the NPC add-ons and the spawn-zone AIs. Everything they require must already be on the object, so Unity never adds components on its own. Features themselves can't be attached.
- `detach` refuses the feature component itself (use `remove`), and a component that another one requires.
- A `set` without `from` is allowed only after an `add` or `attach` of that component in the same file. The parser checks that an `add` comes before any other edit of its ID, and that a detached component isn't also set or attached.
- Until the dialog's Apply, an added object is hidden and not saved, and attached components are already on their objects, so later edits can set their fields. Cancelling, or any conflict, destroys both.

**Every edit names the value it expects,** or what it creates, so each is one of:

| Status | Meaning |
|---|---|
| Change | The feature has the `from` value. For a `set` without `from`, the component was added by this run |
| Already applied | It has the `to` value. A `remove` whose ID is gone counts as applied. So does an `add` whose ID is already that class on that tile, an `attach` whose component is there, and a `detach` whose component isn't |
| Conflict | Anything else: the ID is missing or on two features, the value matches neither, a field doesn't exist or doesn't take that value, or a removal would also delete child objects, a prefab instance's part, or another feature. An `add` whose ID exists otherwise, an `attach` or `detach` the rules above refuse, and a `set` without `from` on a component the feature already had |

If any edit conflicts, the dialog lists the conflicts and nothing is applied. Otherwise it lists the changes, the ones already applied, and warnings, then asks to apply. Applying the same file twice is safe, since the second time everything is already applied.

- **The file is checked first.** The parser reports unknown edits and headers, bad IDs and numbers, `from` equal to `to`, a field edited twice, a feature that's removed and also edited, and the ordering rules for added features.
- **Edits run in file order** against staged values, so a list can grow and then have its new element set, and one file can add a feature, attach its add-ons, and set their fields. A new list element starts as a copy of the last one, so that's its `from` value, except in a list that holds `[SerializeReference]` values directly, where it starts as `none`.
- **Moves and adds warn** when the new tile is outside the area's bounds. Moves also warn when the feature's region is in area tiles and stays behind, and when it patrols and its whole route moves with it.
- **Applying** opens the area's scene if needed, makes every change as one Undo step, and leaves the scene unsaved. Cancelling closes a scene it opened.

Code: `Editor/FeatureEditParser`, `FeatureEdit`, `FeatureEditKind`, `FeatureEditFile`, `FeatureEditValues`, `FeatureEditApplier`, `FeatureEditPlan`, `FeatureEditResult`, `FeatureEditStatus`, `FeatureEditCommands`, and `SerializeReferenceTypes`. `FeatureEditApplier.Evaluate` takes the features, grid, and bounds directly, which is what the tests call.

## Writing assets from text

Entity definitions, speakers, and progress keys are ScriptableObjects, which aren't hand-edited as YAML. Asset files in `Maps/assets/` are their text form: Claude writes them, and **Import** on a file's row in the [Authoring window](#the-authoring-window) creates and updates the assets. Like the other text files, the format is for Claude, not for comfortable hand-editing. The folder is gitignored, apart from the round-trip test file.

```
# Comments start with '#'.
== Assets/8. Data/Demo/DEMO_Speaker_Elder.asset
type: SpeakerSO
displayName: Elder
defaultIcon: Assets/3. Sprites/Demo/Faces.png#Elder
expressions.size: 1
expressions[0].name: worried
expressions[0].icon: Assets/3. Sprites/Demo/Faces.png#Elder_Worried

== Assets/8. Data/Demo/DEMO_Elder.asset
type: EntityDefinitionSO
walkTicksPerTile: 20
placeholderColor: 0.4 0.6 0.9
speaker: Assets/8. Data/Demo/DEMO_Speaker_Elder.asset

== Assets/8. Data/Demo/DEMO_Key_GoatsFound.asset
type: ProgressKeySO
id: demo_goats_found
```

- **`== <asset path>`** starts each asset, and one file can hold several, of any of the types. A new asset's path is under `Assets/` and ends in `.asset`, and its folder must exist.
- **`type:`** names the class: `EntityDefinitionSO`, `SpeakerSO`, or `ProgressKeySO`. The list is in `AssetFileImporter`, and a game's own class is added there when one needs it. Animation sets and other one-time setup assets have no text form.
- **`field: value`** lines set serialized fields by the same paths and values as [edit files](#editing-features-from-text), such as `expressions.size` and `expressions[0].icon`. They're written in file order, so set a list's size before its elements. A value is the rest of the line, so paths and text hold spaces without quotes. "Double quotes" are needed only for empty text, or text with spaces at its ends.
- **Fields the file doesn't list keep their values**, so a field set in the Inspector, such as an animation set, survives an import. A new asset starts with its defaults. This differs from dialogue files, which replace the whole asset.

Importing checks the whole file against scratch copies of the assets, and nothing is written if anything fails: an unknown type or field, a bad value, a missing asset or folder, a path that holds another type, a field set twice, and a progress key ID that's badly formed or shared with any other key in the project. Every new asset is created before any field is set, so assets in one file can refer to each other in any order. The dialog lists new assets and every changed field, and warns when an existing key's `id` changes, since progress is saved under it. Assets are saved as they're written. Undo reverts updates, but not new assets. Importing the same file twice is safe.

`py Tools/mapread.py assets <asset or folder>` prints existing assets in this format, skipping other types in a folder, and `--write NAME` writes `Maps/assets/NAME.txt`. `Maps/assets/TEST_assets.txt` is its export of the test assets, and `AssetFileImporterTests` checks that it imports with no changes.

Code: `Editor/AssetFileParser`, `AssetFile`, `AssetFileEntry`, `AssetFileField`, `AssetFileImporter`, `AssetFileImportPlan`, `AssetFileImportItem`, `AssetFileImportCommands`, `FeatureEditValues`, and `Tools/mapread.py`.

## Writing dialogue from text

[Dialogue](dialogue.md) lives in `DialogueSO` assets, which aren't hand-edited as YAML. Dialogue files in `Maps/dialogue/` are the text form: Claude writes them, and **Import** on a file's row in the [Authoring window](#the-authoring-window) writes the assets. Like specs and edit files, the format is for Claude, not for comfortable hand-editing. The folder is gitignored, apart from the round-trip test file.

```
# Comments start with '#'.
== Assets/8. Data/Test/TEST_Dialogue_Talker.asset
speaker: TEST_Speaker_Talker
position: bottom

Hello! Nice day for it.
---
[expression: happy, name: "Talker, Happy", hide icon]
The meadow's just north of here.
---
[speaker: TEST_Speaker_Visitor, icon: Assets/3. Sprites/Test/Faces.png#Visitor_2]
Move along.
choices: Yes | No
cancel: No
```

- **`== <asset path>`** starts each dialogue, and one file can hold several. The path is under `Assets/` and ends in `.asset`.
- **The header** is optional `speaker:` and `position:` (`bottom` or `top`) lines right after `==`, ended by a blank line.
- **`---`** separates pages. A page's text keeps its line breaks, and blank lines at its start and end are dropped.
- **A `[…]` line** as a page's first line sets `speaker:`, `expression:`, `name:`, `icon:`, `hide name`, and `hide icon`, separated by commas. Quote a value that has a comma.
- **`choices: A | B`** after the last page, and an optional **`cancel:`** naming one of them, or `none`.
- **Speakers** are a `SpeakerSO`'s file name, searched across the project, or its full path. A name two speakers share is an error. **Icons** are a sprite's asset path, with `#SpriteName` for one cut from a sheet. Both take `none`.
- **A line starting with `\`** is always text, with the `\` dropped, so text can start with `---`, `[`, `#`, `==`, `choices:`, or anything else the format would read.

Importing checks the whole file first, then resolves every speaker, icon, and path, and nothing is written if anything fails. A missing asset is created, so its folder must exist. An existing asset is replaced by the file's version: pages the file leaves out are removed. The dialog lists new dialogues and every changed field, page by page, logs the full list to the Console, and asks before writing. Assets are saved as they're written. Undo reverts updates, but not new assets. Importing the same file twice is safe, since the second time nothing changes.

`py Tools/mapread.py dialogue <asset or folder>` prints existing dialogue in this format, and `--write NAME` writes `Maps/dialogue/NAME.txt`. It writes a speaker by file name when no other speaker shares it, and escapes text lines that need it. `Maps/dialogue/TEST_dialogue.txt` is its export of the test dialogues, and `DialogueImporterTests` checks that it imports with no changes, so a format change made on one side only fails a test.

Code: `Editor/DialogueFileParser`, `DialogueFile`, `DialogueEntry`, `DialogueEntryPage`, `DialogueImporter`, `DialogueImportPlan`, `DialogueImportItem`, `DialogueContent`, `DialoguePageContent`, `DialogueChanges`, `DialogueImportCommands`, and `Tools/mapread.py`.

## Adding a world feature type

1. A `[Serializable]` data class deriving from `WorldFeatureData`, holding area-local tiles.
2. A `WorldFeatureBehaviour` whose `Bake(baker)` calls `baker.Add(data)`. Use `baker.ToLocalTile(position)` for tiles and `baker.LogError` for problems.
3. A `LoadedFeature` subclass that remembers what loading added, and whose `OnUnload` removes exactly that. An entity can use `LoadedEntity`, which `SpawnEntity` returns.
4. A `WorldFeatureType<TData>` whose `Load(ctx, parent, area, data)` checks the record, throwing on bad data with a message naming the area, then adds its state and returns the feature. Convert tiles with `area.ToWorldTile`. `parent` is the area's `LoadedArea`: spawn the entity under it, or add the feature with `AddFeature(feature, parent, data.typedId)`. See [Features and unloading](world-and-areas.md#features-and-unloading).
5. Register the type in the catalogue. The world data asset's `featureTypes` field holds a `WorldFeatureTypesSO`, and `BuildFeatureCatalogue()` builds the catalogue from it, for the root and for the load check. Left empty, it registers only the built-in types. To add your own, subclass `WorldFeatureTypesSO` with a `CreateAssetMenu`, override `Register(catalogue)` to call the base and then register yours, passing any dependencies from serialized fields, and assign an instance to the world data.

The bake's load check then covers the new type: every record must load, and unloading its area must leave nothing behind. See [The bake](#the-bake).

For a feature that needs an ID, derive from `IdentifiedFeatureBehaviour` and `IdentifiedFeatureData` instead, and return the record from `BakeRecord(baker)` rather than calling `baker.Add`. The base bake copies the ID onto the record, and the ID checks cover the new feature automatically.

`PlayerSpawnData`, `PlayerSpawnBehaviour`, and `PlayerSpawnFeatureType` are the example. NPCs and spawn zones are feature types too, with add-on components of their own: see [NPCs and AI](npcs.md). So are interact tiles, triggers, and doors: see [Interaction](interaction.md#authoring), [Triggers](triggers.md#authoring), and [Doors](doors.md#authoring). The first also covers the cutscene picker for `[SerializeReference] ICutscene` fields.

## The test world

**Grid World → Test → Create Test World** replaces everything in the `Test` subfolders of `1. Scenes`, `3. Sprites`, `6. Tiles`, and `8. Data`, so don't keep your own work there. Everything it makes, including the objects in its scenes, is named with a `TEST_` prefix.

- Four 16 px placeholder tiles: `TEST_GroundA`, `TEST_GroundB`, `TEST_Floor`, and `TEST_Wall`.
- `TEST_TilePropertyTable`, `TEST_WorldSettings`, `TEST_WorldData`, and `TEST_AreaA`, `TEST_AreaB`, `TEST_AreaC`, and `TEST_AreaHouse` data.
- Definitions: `TEST_Player` (orange), `TEST_Villager` (blue), `TEST_Guard` (purple, walking at 20 ticks a tile), and `TEST_Slime` (pink, walking at 24), and `TEST_Talker` (blue, with a speaker).
- Dialogue: `TEST_Dialogue_Talker`, `TEST_Dialogue_Sign`, and `TEST_Dialogue_Question` with its answers `TEST_Dialogue_Yes` and `TEST_Dialogue_No`, `TEST_Dialogue_Elder`, `TEST_Dialogue_Talker_MetElder`, `TEST_Dialogue_Friend`, and `TEST_Dialogue_Once`, the speakers `TEST_Speaker_Talker` and `TEST_Speaker_Visitor` with their `TEST_Icon_*` sprites, `TEST_DialogueBoxSettings` with its `TEST_Indicator_Last` sprite, the generated `TEST_Blip_*` sounds in `7. Audio/Test`, plus `TEST_PanelSettings` and its `TEST_UITheme.tss`, and the `TEST_DialogueBox.uss` overrides, for the text box.
- `TEST_Main`: the camera with an audio listener, a `TEST_Dialogue Box` with an audio source, a `TEST_Screen Fade` sorted above the box, and a `TEST_World Root`, which is a `TestWorldRootBehaviour` with `UI/Cancel` as its cancel action. Pressing `Player/Attack` (Enter or left click) asks for the entity the player faces to be removed, and logs it. Pressing `Player/Jump` (Space) plays [the test cutscene](cutscenes.md#the-test-cutscene) with it.
- Three areas in a row, with walls on the outer edges and one block each: `TEST_Area_c`, area `TEST_c` (-24,0 to 0,16); `TEST_Area_a`, area `TEST_a` (0,0 to 24,16); and `TEST_Area_b`, area `TEST_b` (24,0 to 48,16). C touches A but not B, so standing in C deactivates B. The player spawns in `TEST_a` at (5, 5), facing down.
- NPCs:
  - In `TEST_a`, a spinning villager at (3,10), a wandering villager at (15,4) in the region (12,2) to (18,6), and a guard walking back and forth on row 12 between x = 12 and 20, facing outward and waiting a second at each end.
  - In `TEST_b`, a guard looping the rectangle from (28,4) to (40,7), waiting half a second at two corners, and a wandering villager at (38,12) in the region (36,11) to (43,13).
  - In `TEST_c`, a wandering villager at (-12,7) in the region (-16,4) to (-8,9).
- In `TEST_b`, a spawn zone from (41,1) to (45,9) keeping up to 4 wandering slimes, one every 3 seconds. It stops while you're in `TEST_c`.
- In `TEST_a`, a greeter villager at (5,8), three tiles above the player spawn, and an interact tile on the bottom row of the wall block, (8,6) to (10,6). Press `Player/Interact` facing either; see [Interaction](interaction.md#test-content).
- In `TEST_a`, a talking `TEST_Talker` at (2,5), three tiles left of the spawn, a sign at (10,7), on the right of the wall block, and a question with choices at (8,7), on its left; see [Dialogue](dialogue.md#test-content).
- In `TEST_a`, a fader villager at (7,3), two tiles right of and below the spawn, whose interaction fades the screen out and back in. Pressing `Player/Attack` at it while the screen is black shows a cutscene fast forwarding; see [Cutscenes](cutscenes.md#the-test-cutscene).
- In `TEST_a`, a trigger at (5,2), three tiles below the spawn, that spins the player; see [Triggers](triggers.md#test-content). An interact tile at (9,8), the middle of the wall block's top row, unloads that trigger by its feature ID through `TestUnloadFeatureCutscene`: face it from above and press `Player/Interact`, and the trigger stops working until `TEST_a` reloads or the next Play.
- In `TEST_a`, [progress](world-and-areas.md#progress) content, using the keys `TEST_Key_MetElder` (`TEST_met_elder`) and `TEST_Key_TriggerSeen` (`TEST_trigger_seen`) and `TestProgressCutscene`, which shows a dialogue, advances a key, and can unload a feature:
  - An elder villager at (6,12) whose interaction shows `TEST_Dialogue_Elder` and advances `TEST_met_elder`. Talking to `TEST_a_talker` afterward plays its [talk variant](dialogue.md#talk-variants) at once. A friend at (7,12), talking with `TEST_Dialogue_Friend`, loads only once that key is at least 1. `TEST_a` touches both other outdoor areas, so to see the friend appear, go into the house and come back out.
  - A single-use trigger at (2,2), loading only while `TEST_trigger_seen` is 0. Stepping on it shows `TEST_Dialogue_Once`, advances the key, and unloads the trigger, which doesn't come back when `TEST_a` reloads.
- In `TEST_a`, a walled house from (19,8) to (21,10) with a door at (20,8), leading to the `TEST_house` interior in `TEST_Area_house`, which has a mat back out; see [Doors](doors.md#test-content).
- Every feature has an ID: `TEST_player_spawn`, `TEST_a_spinner`, `TEST_a_wanderer`, `TEST_a_patroller`, `TEST_a_greeter`, `TEST_a_fader`, `TEST_a_dance_wall`, `TEST_a_talker`, `TEST_a_sign`, `TEST_a_question`, `TEST_a_dance_trigger`, `TEST_a_unload_trigger`, `TEST_a_elder`, `TEST_a_elder_friend`, `TEST_a_once_trigger`, `TEST_a_house_door`, `TEST_house_exit`, `TEST_b_patroller`, `TEST_b_wanderer`, `TEST_b_slime_zone`, and `TEST_c_wanderer`.

Each asset gets its settings before it's first written, because values set after `CreateAsset` were sometimes lost when an asset was recreated at the same path. At the end, the tool checks that `TEST_WorldData` has its settings, its tile table, and all four areas, and logs an error instead of the success message if not. One bake warning is expected: `TEST_a` bakes before the house, so its door warns that `TEST_house` isn't in the world yet.

Open `TEST_Main` and press Play. Area sizes are constants in `CreateTestWorld`, to make a large-area test easy.

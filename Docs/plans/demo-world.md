# Plan: demo world milestone

Build a large(ish) playable world using only features that already exist, through the authoring path a real game would use: Claude writes specs, edit files, dialogue files, and asset files, and the developer runs them from the [Authoring window](../authoring-areas.md#the-authoring-window), reviews the result, and saves. No single menu command builds the world, so the milestone tests the tools as well as the framework, and any gap it finds is fixed in the tools rather than worked around.

Tool fixes go in `GridWorld.Editor` and `Tools/mapread.py`. The world's own code, such as its cutscenes and its boulders and ice, goes in a separate `Demo` assembly, and the core is left alone: a change the demo needs in `GridWorld` is proposed on its own and built only once approved. The world's content is a demo and stress world, not a game: it's prefixed `DEMO_`, as [unity-assets.md](../../.claude/rules/unity-assets.md) describes. No LPE changes.

Status: in progress. Slice 1, asset files, is built. The plot and gates are outlined, and the Demo mechanics and the core changes they need are designed. Section 1, the village, is outlined, and its Demo pieces are built. Layouts and later sections aren't planned yet.

## Who does what

- **The developer, once, in the Editor:** the world data, world settings, tile property table, entity animation sets, and the main scene with its root, camera, dialogue box, and fade. These are one-time setup, so they get no text path.
- **Claude, as text:** area specs and legends, feature edit files, dialogue files, and [asset files](../authoring-areas.md#writing-assets-from-text) for entity definitions, speakers, and progress keys.
- **The developer, per file:** **Build**, **Apply**, or **Import** in the Authoring window, then review and save.

## Slice 1: asset files (built)

Text files in `Maps/assets/` that create and update `EntityDefinitionSO`, `SpeakerSO`, and `ProgressKeySO` assets, imported from the Authoring window and exported by `mapread.py assets`. See [Writing assets from text](../authoring-areas.md#writing-assets-from-text). Edit files gained colours and `path#Name` sub-asset references along the way.

Decided while building:

- The importable types are a fixed list of the three in `AssetFileImporter`. A game's own type is added there when one needs it.
- Fields a file doesn't list keep their values, and a new asset starts from its defaults.
- Animation sets have no text form: they're part of the one-time setup.
- One file can mix types, since `type:` is per asset.

## The Demo assembly

`2. Scripts/Demo/`, namespace `Demo`, referencing `GridWorld` and LPE but not `Game`. It holds the world's code, built on the framework's extension points: `ICutscene` classes, a `WorldFeatureTypesSO` subclass for its feature types, and editor checks in a `Demo.Editor` assembly. Until escort needs a system of its own, it needs no root or phase manager, so the demo runs on the framework's `WorldRootBehaviour`. `Demo.Tests` runs cutscenes through the framework's phases with a small test world of its own, using only GridWorld's public API.

**Order:** the Demo pieces that need no core change are built first. Quests that depend on a [core change](#core-changes) get a placeholder in their area, such as a warden who says the way isn't ready, until that change is approved and built.

| Piece | What it does |
|---|---|
| `ConditionalCutscene` (built) | Runs one cutscene if a progress condition holds and another if it doesn't. A warden's interaction: if the task is done, open the gate, and otherwise give a hint. Without it, an interaction can't check progress, and a gate would open only when its area reloads |
| `QuestionCutscene` (built) | Asks a dialogue with choices and runs a cutscene for each choice, so a pick can advance progress. It can name an NPC who asks, which stays locked so a choice can move it. A choice's cutscene is built once the question closes, so it can act only on the player and that NPC. `Game`'s `TestQuestionCutscene` only shows a different answer |
| `GateCutscene` (built) | Shows a dialogue, raises a key to a value, and unloads features, like `TestProgressCutscene` but in `Demo`, so the demo doesn't depend on test code. Raising rather than advancing lets the wood stacks set 1, 2, or 3, and makes running it again harmless. Optionally names an NPC, who turns to the player and speaks the dialogue, then walks aside |
| `ProgressIs` (built) | A progress condition: the key's value is exactly n. For keys read as a choice, such as [the wood type](#wood-choice) |
| `ToggleCutscene` | See [Switches](#switches) |
| `PositionCheckCutscene` | See [Positioning NPCs](#positioning-npcs) |
| `FleeAI` and its add-on | See [Herding](#herding) |
| `RaceCutscene` | See [Races](#races) |
| `PushCutscene` | A boulder's interaction: see [Boulders](#boulders). Needs core change 1 |
| `IceFieldBehaviour` and `SlideCutscene` | See [Ice](#ice). Needs core change 1 |
| `FollowAI` and a swap system | See [Escort](#escort). Needs core changes 2 and 3 |
| `SentryAI` and `SpottedCutscene` | See [Stealth](#stealth). Needs core change 4 |

### Gates

A gate is one tile wide: a gap in a wall, or a door. It's blocked by an entity, which is a warden NPC, or an invisible one on a door, whose definition's `placeholderColor` has an alpha of 0, so it draws nothing but still occupies the tile. Interacting with an invisible blocker can say it's locked. Opening a gate unloads the blocker, and the blocker's load condition, "the gate's key is 0", keeps it gone when its area reloads. One tile each, because one cutscene step unloads one feature by ID, and a gate opens in one go. Talking to a warden again raises the key to the same value, which changes nothing.

### Wood choice

- The wood is picked from one of three stacks, each asking whether to take it with `QuestionCutscene`. Yes raises `DEMO_wood` to 1, 2, or 3 with `RaiseProgress`, inside a `ConditionalCutscene` that runs only while the key is 0, so the first choice sticks. The key's value is read as the type. See [Section 1](#section-1-the-village).
- Later parts come in one variant per type, each a feature on the same tile with a load condition `ProgressIs(DEMO_wood, n)`, so only the chosen one loads. Variants differ by placeholder colour until there's art.
- Only entities appear by progress, and every entity blocks its tile, so variants are things you don't walk over: fence posts, a cart, a signpost, a door blocker. Walk-over variants, such as bridge planks, need props, which the architecture describes but aren't built: a core change for later, if wanted.

### Switches

- Cutscenes can't create entities and keys only go up, so a door that closes again can't reload its blocker. Instead the blocker stays loaded and moves: open teleports it to a parking tile out of reach, and closed teleports it back.
- A switch, an interact tile or a trigger, runs a `ToggleCutscene` naming its blockers and both tiles of each. It reads which tile each blocker is on and swaps it, so one switch can open one door while closing another.
- Doors reset when their area reloads, which suits rooms. Visible blockers, such as gate posts, show each door's state, since door art can't change.

### Positioning NPCs

- Talking to a movable NPC asks where to go, with `QuestionCutscene`, and each answer walks it to a tile with `Walk(npc, tile)`, which pathfinds. These NPCs have no AI, so they stay put.
- A judge's `PositionCheckCutscene` reads the named NPCs' tiles while building and runs one cutscene if every NPC is on its tile, and another if not. A solved arrangement is kept with a key, since positions reset when the area reloads.

### Herding

- A `FleeAI` steps away from the player when they're within a set distance, and stops fleeing once inside its pen's rectangle, so a herded animal stays in.
- The pen's trigger lets NPCs fire it, and its cutscene counts the named animals inside the rectangle, advancing the key once they're all in.

### Races

- Starting a race runs a `RaceCutscene`: NPC racers run their routes in parallel branches, locking only the racers, so the player runs freely. Racer speed is each racer's run ticks.
- The finish is a trigger only the player fires, which advances the race key. When the fastest racer arrives, an `Extend` checks whether the player's key went up first and plays the win or loss dialogue.

### Boulders

- A boulder is an NPC with a boulder definition, and its interaction is a `PushCutscene`. Facing it and pressing interact pushes it one tile away from the player, if that tile can be entered and is free.
- A boulder's cutscene can hold a goal tile, a key, and gate IDs: when the boulder lands on its goal, the key advances and the gates unload. The plate under the goal is only art.
- A boulder goes back to its baked tile when its area reloads, which resets an unsolved puzzle. A solved one stays solved through its key.
- Pushed boulders don't slide on ice in the first version, since a push cutscene can't find the ice field.
- Later, optional: pushing by walking into a boulder, once core change 2 exists.

### Ice

- An `IceFieldBehaviour` is a world feature of any shape. Its bake reads its tiles from the ice tilemap it names, so the painted art is the data. Its `Load` adds a trigger on each tile, all running one `SlideCutscene` that holds the field's tiles, and `Unload` removes them.
- Finishing a step onto ice starts the slide. In the facing direction, while the next tile can be entered and holds no entity, the player slides on: onward if the tile is in the field, or onto it and stops if it isn't. So a slide stops at an obstacle, or one tile off the ice.
- The player is locked while sliding, so input is ignored and the field's triggers don't fire again mid-slide. Only the player slides: the triggers don't fire for NPCs.
- Touching ice must be one field, or a slide from one into the other would stop on ice. The recommended authoring is one field per area, covering every ice cell. Several fields in an area are allowed, and the Demo bake check rejects two whose tiles touch, naming both. Ice mustn't touch an area's edge, since fields can't cross areas. That's documented, not checked.
- The slide uses the walk animation.

### Escort

- A `FollowAI` keeps an NPC on the tile behind the player, and a trigger at the destination finishes the escort.
- Walking back into the follower must swap the two. A Demo system in the cutscene phase reads failed moves, and when the player is blocked by their follower, starts a cutscene that swaps them. That system needs a Demo root and phase manager, the framework's documented way for a game to add systems.

### Stealth

- A `SentryAI` looks along its facing up to a set range, stopping at a tile it can't see past or an entity. When it sees the player, it requests a `SpottedCutscene`: a pause, the sentry walks up, says its line, then sends the player back or lets them pass. A key per sentry stops it spotting again.
- An AI doesn't run while its entity is locked, so a sentry can't spot the player again during its own cutscene.

### Core changes

Each is proposed and approved on its own, after the Demo pieces that need none.

| # | Change | For | Why |
|---|---|---|---|
| 1 | `CutsceneBuildContext` gains `IPerm_ReadTileAccess` | Boulders, ice | Pushes and slides work out where they stop while building, and no cutscene context can read tiles. Read-only, like the entity and progress reads building has |
| 2 | Build the `failedMoves` hook | Escort, walk-into pushing | The architecture describes it, but nothing writes it |
| 3 | A step that swaps two entities | Escort | Movement rules out swaps, and a teleport onto an occupied tile lands somewhere else |
| 4 | `AIContext` gains `IPerm_RequestCutscenes` | Stealth | An AI can't start a cutscene. It widens what an AI may do, so it's decided on its own |

## Plot and gates

You're an apprentice lamplighter, sent up the valley to relight the old beacon on the summit. The road is closed by gates, each kept by a warden who wants something done first. Each gate shows off different features, and the world changes as you go: talk variants, NPCs that appear once a key is reached, and one-time intro triggers for new areas.

| # | Gate | Task | Features | Placeholder until |
|---|---|---|---|---|
| 1 | Village gate | Collect wood and choose its type, which decides what some later things look like | `QuestionCutscene`, `ProgressIs` variants, a warden with `ConditionalCutscene` | |
| 2 | Pasture fence | Herd three goats into the pen | `FleeAI`, the pen check | |
| 3 | Forest lodge | Find the hidden key on a stump, then get through the lodge's switch doors | A hidden item on an interact tile, an invisible door blocker, an interior with two doors as a passage, switches | |
| 4 | Quarry gate | Push boulders onto their goals | Boulders | Core change 1 |
| 5 | Crossroads town | Set up the festival: tell the performers where to stand, then win the town race | Positioning NPCs, a race with NPC racers, a town with interiors | |
| 6 | Frozen cave | Cross the ice to the echo, and answer its riddle | Ice fields, cave interiors chained by doors, `QuestionCutscene` | Core change 1 |
| 7 | Watch post | Get past the sentries | Stealth | Core change 4 |
| 8 | Summit | Light the beacon | An ending trigger with a fade, then talk variants everywhere | |

A side quest escorts a lost child home from the forest to the village: `FollowAI` and swapping, a placeholder until core changes 2 and 3.

Order puzzles, such as bells rung in sequence, are deferred: a Demo manager could track the order and reset it, with one key for completion. Mobs as moving obstacles, arrow tiles, and warp pads are left out, since they repeat what other mechanics show.

Every area also gets signs and ambient wildlife from spawn zones, such as critters in the forest and bats in the cave. That's around ten outdoor areas in a winding chain and six or more interiors. Puzzle details and layouts are planned per area, when it's built.

## World building

Beyond the gates, the world should feel lived in: townsfolk and travellers with their own dialogue, talk variants that react to progress, side areas and interiors worth exploring, signs, and decorations. The developer provides the art, and placeholders stand in until it arrives.

Each section of the world is planned when we reach it, in its own subsection here, before it's built. A section plan covers:

- Its areas and their layout.
- Its NPCs and their dialogue.
- Its puzzle details.
- The art it needs, as a list for the developer.
- Which Demo pieces it uses.

Each section goes through these steps:

1. **Outline its contents:** beats, NPCs, the gate task, and progress keys.
2. **Plan its layout and theme,** ending with the art list, so the developer can make art while the scripts are written.
3. **Write the scripts,** with tests. They come before the build, since records hold their cutscenes with `[SerializeReference]` and the classes must exist first.
4. **Block out the areas:** tiles painted with placeholder art, and the area bounds, so the layout can be walked early.
5. **Add the content** through spec, edit, dialogue, and asset files: NPCs, triggers, gates, dialogue, and keys.
6. **Playtest,** then swap in the art.
7. **Log the session** and update this plan.

The first section also carries the one-time costs: the Demo assembly, the demo prefix, and the Demo world data.

### Themes

Each section has its own palette and tries out a different kind of art, so the developer gets a feel for a range of styles.

| # | Section | Theme | Art it tries out |
|---|---|---|---|
| 1 | Village | Autumn evening: warm amber and brown, thatch, timber frames | Buildings, cobbles, a stream with banks, autumn trees, interiors |
| 2 | Pasture | Bright spring meadow, open and green | Fences (the wood variants), stone walls, animals, open ground |
| 3 | Forest lodge | Dense dark pines, moss, dappled light | Thick forest edges, a log cabin, overhanging canopy, which needs the `Above` sorting layer |
| 4 | Quarry | Dry ochre and grey stone, dust | Cliffs and rock faces, boulders, sparse scrub |
| 5 | Crossroads town | Colourful festival: bunting, plastered walls | Many buildings, stone paving, stalls, crowds of NPCs |
| 6 | Frozen cave | Cold blues, ice sheets, crystals | Cave walls, ice that reads clearly as a mechanic, darkness |
| 7 | Watch post | Highland dusk, purple heather, torches | A wooden palisade, evening lighting, sentry towers |
| 8 | Summit | Night, snow, the beacon's glow | Snow, a night palette, a lit beacon |

How each session went is noted in the [session log](demo-world-sessions.md), so the workflow can be reviewed and settled into the `/build-area` skill or the rules.

### Section 1: the village

Status: outlined, laid out, and its Demo pieces are built. Next, the blockout.

**Areas**

- `DEMO_Home`: the mentor's cottage, an interior. The player starts here, and a door leads out to the village.
- `DEMO_Village`: outdoors, with a few cottages, a well and square, a woodyard to one side, and the village gate on the north edge, leading to the pasture.
- `DEMO_Neighbour`: one more house interior to explore. Optional.
- The store is outside only in this section.

**Beats**

1. The mentor, an old lamplighter, sends the player up the valley to relight the beacon. Their talk varies before the wood, after it, and after the gate opens.
2. The gate warden stands on the gate tile and asks for wood from the woodyard, since the gate lamp's posts have rotted. Their interaction is a `ConditionalCutscene`: without wood, a hint, and with it, a `GateCutscene` that advances `DEMO_gate1` and walks the warden aside.
3. The warden is two features: one on the gate tile, loaded while `DEMO_gate1` is 0, and one beside the gate, loaded once it's 1. The cutscene walks the first aside, and the next reload swaps in the second.
4. The woodyard has three wood stacks, oak, pine, and birch, each a blocking entity. Interacting asks whether to take it, with `QuestionCutscene`. Yes raises `DEMO_wood` to the stack's number and unloads the stack, and its load condition, `ProgressIs(DEMO_wood, n)` negated, keeps it gone. All of it runs inside `ConditionalCutscene(DEMO_wood is 0)`, and otherwise the stack says the player already has wood.
5. The woodcutter, nearby, has a talk variant per wood type, using `ProgressIs`.
6. Through the gate, the road leads to the pasture, where the first wood variants appear. None appear in the village, since a load condition only shows its change after the area reloads.

**Keys**

- `DEMO_wood`: 0 none, 1 oak, 2 pine, 3 birch.
- `DEMO_gate1`: 0 closed, 1 open.

**World building:** three or four villagers with talk variants by progress (a kid, someone at the well, a shopkeeper type, and a neighbour indoors), a sign at the gate, and a spawn zone of wandering hens.

**Demo pieces:** `ConditionalCutscene`, `QuestionCutscene`, `GateCutscene`, and `ProgressIs`, the first non-core batch.

**Theme:** autumn evening in a lamplighter's village. Cottages with warm windows, leaves on the ground, pumpkins by the doors, and unlit street lamps around the square, which the ending could light.

**`DEMO_Village` layout:** 32 × 24 tiles, about 2 × 2 screens at the 15 × 11 view. North is up. A sketch, not a spec: the spec is written from it in the blockout.

```
y23 TTTTTTTTTTTTTTTT=TTTTTTTTTTTTTTT   road north to the pasture
y22 TTTT~TTTTTTTTTTP=PTTTTTTTTTTTTTT   P = the rotted gate lamp posts
y21 TT##~###########=#############TT   # = village wall; the gate gap is x16
y20 TT,,~,,,,,,,,,,,G,s,,,,,,,,,,,TT   G = warden (steps left to x15), s = sign
y19 TT,,~,,,,,,,,,,,=,,,,,,,,,,,,,TT
y18 TT,,~,,HHHHH,,,,=,,,,,,fffffffTT   H = the store (outside only)
y17 TT,,~,,HHHHH,,,,=,,,,,,fL,,,LfTT   f = woodyard fence, L = log piles
y16 TT,,~,,HHHHH,,,,=,,,,,,fS,S,SfTT   S = the oak, pine, and birch stacks
y15 TT,,~,,HHDHH,oooooooo,,,f,,,,,fTT   o = cobbled square
y14 TT,,~,,,,===oooooooo,,,f,,,,,fTT
y13 TT,,~,,,,,,,ooomoooo,,,f,,,,,fTT   m = market stall (the shopkeeper)
y12 TT,,~,,,,,,,oooWWooo====,C,,,fTT   W = well, C = woodcutter, woodyard gate at x23
y11 TT,,~,,,,,,,oooWWooo,,,f,,,,,fTT
y10 TT,kb=======oooooooo,,,f,,,,,fTT   b = footbridge, k = kid fishing
y9  TT,,~,,,,,,,oooooooo,,,fffffffTT
y8  TT,,~,,,,,,,,,,==,,,,,,,,,,,,,TT
y7  TT,,~,,HHHHH,,,==,,,HHHHH,,,,,TT   hens wander in the gardens between the houses
y6  TT,,~,,HHHHH,,,==,,,HHHHH,,,,,TT
y5  TT,,~,,HHHHH,,,==,,,HHHHH,,,,,TT
y4  TT,,~,,HHDHH,,,==,,,HHDHH,,,,,TT   the mentor's cottage (left), the neighbour's (right)
y3  TT,,~,,,,=,,,,,==,,,,,,=,,,,,,TT
y2  TT,,~,,,,==============,,,,,,,TT
y1  TTTT~TTTTTTTTTTTTTTTTTTTTTTTTTTT   ~ = stream, running north to south
y0  TTTT~TTTTTTTTTTTTTTTTTTTTTTTTTTT
```

- The route: out of the cottage at the bottom left, past the neighbour's, north to the square, the warden at the gate, east to the woodyard, then back and out through the gate. Across the footbridge, the stream's west bank is a side spot with the kid.
- The gate gap is entered only from (16, 20), so the warden blocks it standing there. Opening it walks the warden left to (15, 20), where the second warden feature stands once `DEMO_gate1` is 1.
- The rotted lamp posts flank the road just outside the gate. New posts in the chosen wood can replace them later.
- Buildings are multi-tile art on a tilemap, with a blocking footprint and a walkable door tile holding the door feature. The store is outside only, with a "closed for stock-taking" sign at its door.

**Interiors:**

```
DEMO_Home (9 × 7)            DEMO_Neighbour (7 × 6)
#########                    #######
#F..BB.s#   F fireplace      #KK.SS#   K kitchen counter, S shelves
#.......#   B bed            #.....#
#.M.TT..#   M mentor         #.TT.N#   T table, N neighbour
#.......#   T table          #..c..#   c cat, an entity
#r.....r#   s lamp shelf     ###D###
####D####   r rugs
```

The mentor's cottage has lamplighter details: oil cans, a ladder, and a shelf of lamps.

**Art for the developer.** Until it arrives, a `village.json` legend uses the `SAMPLE` tiles and `TEST_Wall` blocks, so the blockout can go first.

- Ground tiles: autumn grass, dirt path, cobbles, path and cobble edges (rule tiles), a stream with banks (ideally an autotile), a wooden footbridge, and doodads: fallen leaves, small flowers, pumpkins.
- Structures: two cottage exteriors, about 5 × 4 with a door; a store exterior; the stone village wall with ends at the gap; the woodyard fence; autumn trees, 2 × 2 like the `SAMPLE` ones; bushes.
- Decorations: a well (2 × 2), a street lamp, a market stall, log piles and a chopping block, barrels and crates, a signpost, the rotted lamp posts.
- Characters, each a four-direction set: the apprentice (player), the mentor, the warden, the woodcutter, four villagers (the kid, the shopkeeper, a villager at the well, the neighbour), a hen, and a cat.
- Static entities: the oak, pine, and birch stacks, in three clearly different wood colours, which also set the later variants' look.
- Interior tiles: a wooden floor, walls with a top edge, a door exit, and furniture: fireplace, bed, table and chairs, shelves, kitchen counter, rugs, lamp props.
- Portraits are optional.

## Later slices: building the world

Not planned in detail yet. The Demo pieces come first, each with tests, then the world is built area by area through the authoring path, each slice small enough to play-check when it lands.

- Gaps the tools show along the way are recorded here and fixed in the tools, each with its own approval.
  - **Animation sets need an authoring path** (found in the village art import). Asset files can't create or fill `EntityAnimationSO`, so each set is made by hand and filled with **Fill From Sheet**, which also can't handle a single-sprite entity such as a wood stack. Not designed yet. This brings animation sets out of the "one-time setup assets" in [Not in this milestone](#not-in-this-milestone).
- A `/build-area` skill, written once the steps are proven on the first areas, so later areas follow the same workflow.
- An EditMode test runs the load check over the demo world, so broken data fails a test.
- The world doubles as the large area stress test and the area activation hitch measurement in [open decisions](../open-decisions.md#checks-and-open-items-from-settled-design).

## Open questions

| Question | Lean |
|---|---|
| Art | Only the `SAMPLE` grass, path, flower, rock, and tree tiles, and the `TEST_` placeholders, exist. There's no water, building, or fence art. The developer provides the art. Until it arrives, use placeholders, such as `TEST_Wall` blocks for buildings |
| Portraits | Only the `TEST_` icons exist. Show names without icons until there's art |
| Tile size | 16 × 16 pixels, with pixels per unit to match. It suits the genre and keeps four-direction character sets quick to draw. The developer decides |

## Not in this milestone

New core gameplay features, such as props, ledges, or saving, and a text path for the one-time setup assets. The demo's own mechanics live in `Demo`.

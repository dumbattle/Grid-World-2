# Plan: demo world milestone

Build a large(ish) playable world using only features that already exist, through the authoring path a real game would use: Claude writes specs, edit files, dialogue files, and asset files, and the developer runs them from the [Authoring window](../authoring-areas.md#the-authoring-window), reviews the result, and saves. No single menu command builds the world, so the milestone tests the tools as well as the framework, and any gap it finds is fixed in the tools rather than worked around.

The framework code goes in `GridWorld.Editor` and `Tools/mapread.py`. The world's content is demo content, not a game: see the open questions. No LPE changes.

Status: in progress. Slice 1, asset files, is built. The world's contents aren't planned yet.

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

## Later slices: building the world

Not planned yet. The world is built area by area through the authoring path, and each slice is small enough to play-check when it lands. Planning them starts after slice 1, with the world's layout and contents.

- Gaps the tools show along the way are recorded here and fixed in the tools, each with its own approval.
- A `/build-area` skill, written once the steps are proven on the first areas, so later areas follow the same workflow.
- An EditMode test runs the load check over the demo world, so broken data fails a test.
- The world doubles as the large area stress test and the area activation hitch measurement in [open decisions](../open-decisions.md#checks-and-open-items-from-settled-design).

## Open questions

| Question | Lean |
|---|---|
| The rules say no real game is built in this project, and `Game` is for testing only. Is a demo world allowed? | Yes, as a demo and stress world: content prefixed `DEMO_`, assets in `8. Data/Demo/` and `1. Scenes/Demo/`, and a line about the prefix in [unity-assets.md](../../.claude/rules/unity-assets.md), which needs its own approval |
| Art | Only the `SAMPLE` grass, path, flower, rock, and tree tiles, and the `TEST_` placeholders, exist. There's no water, building, or fence art. Use `TEST_Wall` blocks for buildings until real art exists |
| `TestProgressCutscene` for demo content | Reuse it as it is: it shows a dialogue, advances a key, and removes a feature, which covers the common cases. Only its name says "Test" |

## Not in this milestone

New gameplay features, such as props, ledges, or saving, and a text path for the one-time setup assets.

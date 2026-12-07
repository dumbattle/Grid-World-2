# Plan: authoring catch-up milestone

The text authoring tools, [map specs](../authoring-areas.md#drafting-areas-from-specs), [`mapread.py`](../authoring-areas.md#reading-the-world-from-python), and [feature edits](../authoring-areas.md#editing-features-from-text), were built before cutscenes, interaction, dialogue, triggers, doors, and interiors. This milestone brings them up to date, so an area can be built and changed from text files, including interiors, feature placement, signs, triggers, doors, NPC talk, and dialogue text, with the Editor used only to review and save.

Everything goes in `GridWorld.Editor` and `Tools/mapread.py`. No LPE or runtime changes.

These tools are Claude's authoring path only. The developer doesn't write or change specs, edit files, or dialogue files by hand: Claude writes them, and the developer runs the menu command and reviews the result in the Editor. So formats are designed for Claude to read and write, not for comfortable hand-editing.

Status: slices 1 and 2 are done. Slices 3 and 4 are planned.

## Slice 1: interiors in specs (done)

The [authoring docs](../authoring-areas.md#specs) describe it as built.

- Specs use local bounds, as on `AreaBehaviour`, so existing outdoor specs didn't change.
- An `interior: true` header. Building passes it to `NewAreaRequest.interior`. Applying refuses a spec whose bounds differ from the area's local bounds, or whose interior flag doesn't match, through `MapSpecChecks.FindMismatches`.
- `mapread.py` reads local bounds, so `area` and `spec` work on interiors. `overview` marks interiors and leaves them off its map, `edges` ignores them, and `spec` writes the header. `features` already used scene tiles.
- Tests: the parser with the header, and `MapSpecChecksTests`. `Maps/areas/TEST_cabin.txt` builds a test interior in the Manual WorldData.

## Slice 2: cutscenes readable and editable (done)

The [authoring docs](../authoring-areas.md#editing-features-from-text) describe it as built.

- `features` prints a `[SerializeReference]` field's class, then its fields under the field's path, or `none`.
- `set` reaches fields inside a cutscene, such as `InteractTileBehaviour.cutscene.dialogue`, and a missing one says what the field holds.
- `set` on the field itself changes its class or clears it with `none`, starting from the class's defaults. Setting a field and then changing the class in the same file is a conflict.
- `SerializeReferenceTypes` lists the classes a field can hold, shared with the Inspector's cutscene picker, and resolves short and `Namespace.Class` names.
- Tests: `FeatureEditCutsceneTests`. Checked in the Editor by changing the sign and dance wall in `TEST_a`.
- Known limit: if two usable classes share a short name, C# names them `Namespace.Class` but `features` prints the short name.

## Slice 3: adding features from text

New edits:

```
add     TEST_a_guard  NpcBehaviour        at 12 5
attach  TEST_a_guard  WanderAIBehaviour
detach  TEST_a_guard  WanderAIBehaviour
set     TEST_a_guard  NpcBehaviour.definition  to "Assets/8. Data/Test/TEST_Villager.asset"
```

- `add` creates an object at the centre of the tile, with any non-abstract `IdentifiedFeatureBehaviour`, and sets its ID. Unity's `Reset` runs, so defaults such as a 5×5 wander region apply. It's already applied if the ID exists with that component on that tile, and a conflict if the ID exists otherwise.
- `attach` and `detach` add or remove any component from `2. Scripts`, such as an AI profile or the Talk add-on.
- A `set` may leave out `from` only for a feature or component added in the same file. Applying the file again stays safe: the set is already applied if the value matches, and a conflict otherwise.
- Edits run in file order, so one file can add, attach, and set.
- Tests: add, attach, detach, already applied, ID clashes, and a `set` without `from` on a feature the file didn't add.

## Slice 4: dialogue from text

Dialogue lives in `DialogueSO` assets, which can't be hand-edited as YAML, so there's no way to draft it from text today.

Files go in `Maps/dialogue/`, and one file can hold several dialogues:

```
== Assets/8. Data/Test/TEST_Dialogue_Talker.asset
speaker: TEST_Villager
position: bottom

Hello! Nice day for it.
---
[expression: happy]
The meadow's just north of here.
---
[speaker: TEST_Guard, name: ???]
Move along.
choices: Yes | No
cancel: No
```

- `---` separates pages. A `[…]` line sets the page's speaker, expression, name, icon, or hidden name or icon.
- **Grid World → Import Dialogue…** creates missing `DialogueSO` assets and updates existing ones through the asset API. It lists the changes page by page and asks before writing, as Apply Spec to Area does.
- `py Tools/mapread.py dialogue <asset or folder>` exports existing dialogue in the same format, so it can be edited and imported again.
- Tests: the parser, the change list, and a round trip of the committed test dialogues.

## Recommendations, not yet confirmed

1. **Where `add` puts objects:** named after the ID, under the area's root object, where features sit today.
2. **Speakers in dialogue files:** the asset's file name, searched across all `SpeakerSO` assets. An ambiguous name is an error, and a full path also works.
3. **Dialogue files:** several dialogues per file, so one file can hold an area's text.
4. **Order:** slices 1 to 4. Slice 2 comes before props, so props get readable cutscenes from the start.
5. **A Claude-facing workflow skill**, after slice 4, needing its own approval: draft a spec, apply it, place features, write dialogue, preview, and run the load check.

## Editor steps

After each slice, run its menu command on a test file and check the result before saving. Claude can't run Editor menu commands.

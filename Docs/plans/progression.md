# Plan: progression milestone

The world changes as the player advances. Cutscenes advance progress keys, authored features load only when their condition holds, and NPCs say different things as progress grows. This settles the **Flags and conditions** entry in [open decisions](../open-decisions.md).

Everything goes in `GridWorld` (`GridWorld.Editor` and `Tools/mapread.py` for slice 4), with test content in `Game`. No LPE changes.

Status: done. All four slices are built; see [Progress](../world-and-areas.md#progress), [Load conditions](../world-and-areas.md#load-conditions), [Talk variants](../dialogue.md#talk-variants), and [Conditions and talk variants](../authoring-areas.md#editing-features-from-text) in edit files.

## Design

- **Progress is integers that never decrease.** A flag is a key that reaches 1, and a counter, such as battles won, is the same key raised further. A key that was never set reads as 0.
- **Lowering a value has its own permission,** `IPerm_RemoveProgress`, held by nothing until something needs it.
- **Changes apply the next time an area loads.** A loaded feature is never swapped live, so there's no reverse index and no presence system. The cutscene that advances progress shows whatever should change right away.
- **Immediate removal goes through `RequestUnloadFeature`,** so only a feature's parent removes it, as the [feature lifecycle](../../.claude/rules/architecture.md#feature-lifecycle) requires.
- **Conditional dialogue is chosen at talk time.** It's read on demand, so nothing loads or swaps, and the usual case, an NPC thanking the player straight after helping them, works without an area reload. This is the one exception to applying changes on load.
- **Saving is left out.** Values are a plain map keyed by ID, so saving them later is simple.

## Slice 1: progress state (built)

- `ProgressKeySO`: an asset with a typed ID that follows the feature ID rules. The ID is the save key, so renaming the asset doesn't break saves.
- `WorldProgress` on `WorldInstance`: a map from ID to `int`, comparing IDs ignoring case.
- Permissions and functions:
  - `IPerm_ReadProgress`: `GetProgress(key)`.
  - `IPerm_AdvanceProgress`: `AdvanceProgress(key, amount)` and `RaiseProgress(key, n)`. A negative amount is an error, and neither lowers a value.
  - `IPerm_RemoveProgress`: defined, held by no context.
- Builder steps `b.AdvanceProgress(key, amount = 1)` and `b.RaiseProgress(key, n)`. `CutsceneContext` gets AdvanceProgress and `CutsceneBuildContext` gets ReadProgress, so an `Extend` branches on progress with plain `if`s.
- A read-only list of progress values on the root's Inspector in Play mode.
- Tests: values never decrease, keys compare ignoring case, a missing key reads 0.

## Slice 2: load conditions (built)

- `ProgressCondition`, stored with `[SerializeReference]`: `ProgressAtLeast(key, n)`, `ProgressNot`, `ProgressAll`, and `ProgressAny`, with an Inspector dropdown that shares its code with the cutscene picker. An empty `All` or `Any` list is an error.
- `IdentifiedFeatureBehaviour` gets an optional `loadWhen`, and the bake copies it onto `IdentifiedFeatureData` as a separate instance, so every feature type has it.
- `LoadedArea.LoadRecord` checks it. A failed condition leaves the slot empty and isn't an error. `FeatureLoadContext` gets ReadProgress.
- The load check reports bad conditions, such as a null key or a negative `n`, and loads each area with conditions ignored, so features that load only later in the game are still checked. **Check World Loading** also reports bad and duplicate `ProgressKeySO` IDs, and so does the key's Inspector.
- A `loadWhen` on a feature that loads with the world, such as the player spawn, throws at startup, so the bake's load check reports it.
- Tests: a record loads, is skipped, and loads again after progress advances and the area reloads.

## Slice 3: conditional talk (built)

- The Talk add-on and `NpcTalkData` get an optional list of `TalkVariant`s, each a condition and a dialogue. The first whose condition holds wins, and the existing dialogue is the fallback. A variant with no condition, a bad condition, or no usable dialogue is a bake and load error, and the bake copies each condition.
- `TalkCutscene` holds the variants and picks the dialogue when it's built, so the line changes straight after progress advances.
- Tests: the fallback, the first true variant winning, a change after advancing with no reload, and the bake and load errors.

## Slice 4: authoring from text (built)

- Feature edit files set and clear `loadWhen` and talk variants with the existing `set` edit, which already handles `[SerializeReference]` fields. No new syntax.
- Growing a list with a `.size` edit gives each `[SerializeReference]` value inside a new element its own deep copy, so a new talk variant doesn't share its condition with the one above.
- `mapread.py features` exports them, and prints an empty `[SerializeReference]` field as `none`.
- Tests: setting, nesting, and clearing conditions, adding and clearing talk variants, applying a file twice, a class that isn't a condition, and growing both kinds of list.

## Test content

In `Game`, prefixed `TEST_`, built by Create Test World:

- Talking to the elder advances `TEST_met_elder`, and the talker by the spawn says its variant at once. The elder itself uses a custom cutscene to advance the key, and an NPC has only one interaction.
- A second NPC with `loadWhen: AtLeast(TEST_met_elder, 1)` appears after going into the house and back out.
- A single-use trigger with `loadWhen: Not(AtLeast(TEST_trigger_seen, 1))`, whose cutscene advances that key and removes the trigger with `RequestUnloadFeature`.

## Recommendations

1. **Single-use triggers** (confirmed, built in slice 2) use `loadWhen` plus a cutscene that removes the trigger, rather than an `enabledWhen` each system checks when firing, so the logic stays in one place. Add a helper if the extra line gets repetitive.
2. **Game-defined conditions** (not yet confirmed), such as "has item", wait until the game extension pattern is proven and a real case needs one.
3. **Naming rules** (not yet confirmed): add "Advance" and "Remove" to [naming-rules.md](../../.claude/skills/capability-review/naming-rules.md). This changes a skill file, so it needs its own approval.

## Not in this milestone

Saving, conditions on spawn zone mobs, swapping features live without an area reload, game-defined conditions, and setting progress from the debug view.

## Editor steps

None. Create Test World builds the test content.

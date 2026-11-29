# Dialogue

Text shown in a box at the bottom of the screen, one page at a time, by a cutscene step. Talking to an NPC and reading a sign are both small cutscenes. The design rules are in [architecture.md](../.claude/rules/architecture.md#cutscenes-and-dialogue). Cutscenes are in [cutscenes.md](cutscenes.md), and the interact press that starts them is in [interaction.md](interaction.md).

Code: `GridWorld/Dialogue/`, `Functions/DialogueFunctions.cs`, `NPCs/NpcTalkBehaviour.cs`, `NPCs/NpcTalkData.cs`.

## `DialogueSO`

*Create → Grid World → Dialogue.* A list of pages of text. Only the text box reads them, so a game can add localization in one place. A dialogue with no pages is an error wherever it's used.

## Playing dialogue

`b.PlayDialogue(dialogue)` is a builder step. It locks the player, so only one dialogue can show at a time. It throws while building if the dialogue is null or has no pages, or the world has no player, and the cutscene is then dropped with an error.

The step runs a `PlayDialogueSequence`:

1. On its first tick, it posts a `DialogueRequest` (the dialogue and the cutscene that posted it) to `WorldInstance.dialogue`, through `PostDialogue`. Posting while another dialogue shows throws.
2. It waits until the text box marks the request finished.
3. On the first tick after that, it clears the request and is done, so the next step starts on that tick.

When a cutscene ends, `EndCutsceneAt` also clears any dialogue it posted and didn't clear. A cutscene that throws while its dialogue shows can't leave the box open.

| Function | Permission | What it does |
|---|---|---|
| `PostDialogue(request)` | PlayDialogue | Posts a request. Throws if one is already posted |
| `ClearDialogue(request)` | PlayDialogue | Clears it, if it's still the one posted |
| `TryGetDialogue(out request)` | ShowDialogue | The posted request, including one that's finished but not yet cleared |
| `FinishDialogue()` | ShowDialogue | Marks the posted request finished |
| `AddDialogue(id, dialogue)` | SpawnEntities | Gives an entity its `dialogue` component. Throws on a null dialogue, a missing entity, or a second one |
| `TryGetEntityDialogue(id, out dialogue)` | ReadEntities | Reads the `dialogue` component |

`CutsceneContext` holds PlayDialogue. `DialogueUIContext`, the text box's context outside the phases, holds only ShowDialogue.

## Talking NPCs

The **Talk add-on** (`NpcTalkBehaviour`) holds a `DialogueSO`. A missing dialogue or one with no pages is a bake error, and `NpcTalkData` checks the same at startup. At startup it:

- adds a `TalkCutscene(npc)` as the NPC's interaction. An NPC that also has an Interact add-on gets a second interaction, which is a startup error naming the area.
- gives the NPC a `dialogue` component, which is in the cleanup registry, so a despawn removes it.

`TalkCutscene` reads the NPC's `dialogue` component when it's built, so a game that changes the component changes what the NPC says. It turns the NPC to face the player, then plays the dialogue. When the two aren't side by side, such as across a counter, the NPC faces the opposite of the player's facing. The NPC keeps facing the player afterwards, until its AI turns it. An NPC with no `dialogue` component, or one that's been despawned, drops the cutscene with an error.

## Signs

`ShowDialogueCutscene` is a serializable cutscene with a `DialogueSO` field, so it shows in the cutscene picker. Put it on an Interact Tile for a sign. It only plays the dialogue. With no dialogue set, the cutscene is dropped with an error.

## The text box

`DialogueBox` is the logic, in plain C#: which request is open and which page shows.

- `Sync(ctx)` opens on a newly posted request at its first page, and closes once the request is cleared. A finished request that's still posted doesn't reopen it. It returns true when what shows changed.
- `Advance(ctx)` turns the page. On the last page, it calls `FinishDialogue` and closes at once. With the box closed, it does nothing.

`DialogueBoxBehaviour` draws it with UI Toolkit, on the `UIDocument` on the same object: a dark panel with a light border along the bottom of the screen, built in code. A game that wants a different look writes its own box.

## In the root

`WorldRootBehaviour` has a `dialogueBox` field and drives it each frame:

1. **`StoreInput`:** while the box is open, an Interact press goes to `dialogueBox.Advance` instead of `world.input`. The press that closes the box never reaches the world, so it can't start the talk again.
2. **Ticks** run as usual. The tick after the box closes, the cutscene carries on.
3. **After the ticks,** `dialogueBox.Sync` opens or closes the box.

With no box assigned, the root finishes each dialogue at once and logs a warning, so cutscenes don't hang.

## Test content

Made by Create Test World:

- `TEST_Dialogue_Talker` (three pages) and `TEST_Dialogue_Sign` (one page).
- `TEST_PanelSettings`, and `TEST_UITheme.tss` beside it, because a panel made in code has no theme.
- In `TEST_Main`, a `TEST_Dialogue Box` object with the `UIDocument` and `DialogueBoxBehaviour`, assigned to the root.
- In `TEST_a`:
  - **`TEST_a_talker`:** a villager with the Talk add-on, three tiles left of the player spawn, at (2,5).
  - **`TEST_a_sign`:** an interact tile on the middle of the wall block's right side, at (10,7). Face it from the right.

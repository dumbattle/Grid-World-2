# Dialogue

Text shown in a box at the bottom or top of the screen, one page at a time and letter by letter, by a cutscene step, optionally ending with choices the cutscene branches on. Talking to an NPC and reading a sign are both small cutscenes. The design rules are in [architecture.md](../.claude/rules/architecture.md#cutscenes-and-dialogue). Cutscenes are in [cutscenes.md](cutscenes.md), and the interact press that starts them is in [interaction.md](interaction.md).

Code: `GridWorld/Dialogue/`, `Functions/DialogueFunctions.cs`, `NPCs/NpcTalkBehaviour.cs`, `NPCs/NpcTalkData.cs`, `NPCs/TalkVariant.cs`.

## `DialogueSO`

*Create → Grid World → Dialogue.* A list of pages, shown one at a time, and an optional **Speaker** that replaces the speaking entity's speaker on every page that doesn't name its own. It's usually left empty. Only the text box reads the pages and choices, so a game can add localization in one place. A dialogue with no pages is an error wherever it's used.

It can also end with **Choices**, a list of strings shown once the last page has fully appeared, and a **Cancel Choice**, the index Cancel picks. The default, -1, means Cancel does nothing. A cancel index that isn't one of the choices is an error when a cutscene plays it. See [Choices](#choices).

Its **Position**, a `DialogueBoxPosition`, is Bottom by default, or Top to show the box at the top of the screen.

Each page is a `DialoguePage`:

| Field | Meaning |
|---|---|
| Text | The page's text |
| Speaker | Who speaks this page. Empty uses the dialogue's speaker, then the speaking entity's |
| Expression | Picks one of the speaker's icons by name. Empty shows its default icon |
| Name Override | Shown instead of the speaker's name |
| Icon Override | Shown instead of the speaker's icon. The expression is then ignored |
| Hide Name, Hide Icon | Hide either one, even when it's set |

## Speakers

*Create → Grid World → Speaker.* A `SpeakerSO` holds a **Display Name**, a **Default Icon**, **Expressions** (named icons, `SpeakerExpression`, matched ignoring case), and a **Text Blip**, the sound played as its letters appear. Any of them can be left empty.

An entity's definition has an optional **Speaker**, so an NPC's dialogues need no speaker of their own. A named character gets its own definition. Generic NPCs that share one also share its speaker, which is usually none.

The text box works out the name and the icon for each page separately:

- **Speaker:** the page's own, then the dialogue's, then the speaking entity's, from `DialogueSO.GetSpeaker(page, entitySpeaker)`.
- **Name:** hidden if the page hides it. Otherwise the page's name override, then the speaker's name. With neither, there's no name tab.
- **Icon:** hidden if the page hides it. Otherwise the page's icon override, then the speaker's icon for the page's expression. An expression the speaker doesn't have shows its default icon and logs a warning naming the dialogue, the page, and the speaker.

So a page can show a name only, an icon only, both, or neither, with or without a speaker asset. `SpeakerSO.TryGetIcon(expression, out sprite)` gives the default icon for an empty expression, and for an unknown one returns false with the default icon.

## Playing dialogue

`b.PlayDialogue(dialogue)` is a builder step with no speaking entity, as a sign uses. It locks the player, so only one dialogue can show at a time. It throws while building if the dialogue is null, has no pages, or has a cancel choice out of range, or the world has no player, and the cutscene is then dropped with an error. It returns the step's `DialogueRequest`, whose `choice` holds the pick once the step is done.

`b.PlayDialogue(dialogue, speakingEntity)` also locks the speaking entity, and reads the speaker on its definition while building, which needs ReadEntityDefinitions on the build context. It throws if the entity doesn't exist.

The step runs a `PlayDialogueSequence`:

1. On its first tick, it posts a `DialogueRequest` (the dialogue, the speaking entity's speaker or null, and the cutscene that posted it) to `WorldInstance.dialogue`, through `PostDialogue`. Posting while another dialogue shows throws.
2. It waits until the text box marks the request finished.
3. On the first tick after that, it clears the request and is done, so the next step starts on that tick.

When a cutscene ends, `EndCutsceneAt` also clears any dialogue it posted and didn't clear. A cutscene that throws while its dialogue shows can't leave the box open.

A [fast forwarded](cutscenes.md#fast-forwarding) dialogue step never shows its dialogue, or closes it at once if it's showing. `SkipDialogue` finishes the request with the dialogue's cancel choice, or -1 if it has none, so a later `Extend` that branches on `choice` takes the cancel branch. A choice the player already made stays.

| Function | Permission | What it does |
|---|---|---|
| `PostDialogue(request)` | PlayDialogue | Posts a request. Throws if one is already posted |
| `ClearDialogue(request)` | PlayDialogue | Clears it, if it's still the one posted |
| `SkipDialogue(request)` | PlayDialogue | Finishes it with the cancel choice, unless the player already finished it, and clears it if it's posted |
| `TryGetDialogue(out request)` | DialogueUI | The posted request, including one that's finished but not yet cleared |
| `FinishDialogue(choice = -1)` | DialogueUI | Marks the posted request finished, with the picked choice. Throws on a choice the dialogue doesn't have |
| `AddDialogue(id, dialogue)` | SpawnEntities | Gives an entity its `dialogue` component. Throws on a null dialogue, a missing entity, or a second one |
| `TryGetEntityDialogue(id, out dialogue)` | ReadEntities | Reads the `dialogue` component |

`CutsceneContext` holds PlayDialogue. `DialogueUIContext`, the text box's context outside the phases, holds only DialogueUI.

### Choices

A cutscene branches on a dialogue's choice in a later `b.Extend(...)`, with a plain `if`. The request is a local in `Build`, not a field, so the cutscene keeps no run state:

```csharp
var answer = b.PlayDialogue(question, npc);
b.Extend((ctx, next) => {
    if (answer.choice == 0) {
        next.PlayDialogue(yes, npc);
    }
    else {
        next.PlayDialogue(no, npc);
    }
});
```

`DialogueRequest.choice` is -1 until the dialogue finishes, and stays -1 for a dialogue with no choices. A talk or sign dialogue with choices shows them, but nothing reads the answer.

## Talking NPCs

The **Talk add-on** (`NpcTalkBehaviour`) holds a `DialogueSO`, and optional [variants](#talk-variants). A missing dialogue or one with no pages is a bake error, and `NpcTalkData` checks the same when the area loads. The bake also warns about a page whose expression its speaker doesn't have, or that picks an expression with no speaker at all, working the speaker out from the NPC's definition. These are only warnings, because the box falls back to the default icon. When the area loads, it:

- adds a `TalkCutscene(npc, variants)` as the NPC's interaction. An NPC that also has an Interact add-on gets a second interaction, which is an error naming the area when it loads.
- gives the NPC a `dialogue` component, which is in the cleanup registry, so a despawn removes it.

### Talk variants

The add-on's optional **Variants** list holds `TalkVariant`s, each a [progress condition](world-and-areas.md#load-conditions) and a `DialogueSO`. The NPC says the first variant whose condition holds, or its usual dialogue if none does. It's checked each time the player talks, so the line changes as soon as progress advances, with no area reload: the usual case of an NPC thanking the player right after a cutscene.

- A variant with no condition, a bad condition, no dialogue, or a dialogue with no pages is a bake error naming the variant's number, and `NpcTalkData` checks the same when the area loads. The load check runs whatever the progress, so a variant that can't hold yet is still checked. A variant with no condition is an error rather than "always", because the usual dialogue already covers that.
- The bake copies each condition, as it does `loadWhen`, so editing the scene afterward doesn't change the baked record.
- The Inspector's **+** duplicates the last variant, and the add-on's `OnValidate` gives the duplicate its own copy of the condition, so editing one variant never changes another.
- The expression warnings above cover every variant's dialogue too.
- Variants are held by the `TalkCutscene`, not a component. The `dialogue` component holds only the usual dialogue.

### The talk cutscene

`TalkCutscene(npc, variants)` chooses its dialogue when it's built: the first variant that holds, otherwise the NPC's `dialogue` component, so a game that changes the component changes what the NPC says. The variants are optional. It turns the NPC to face the player, then plays the dialogue with the NPC as the speaking entity. When the two aren't side by side, such as across a counter, the NPC faces the opposite of the player's facing. The NPC keeps facing the player afterwards, until its AI turns it. An NPC with no `dialogue` component, or one that's been despawned, drops the cutscene with an error.

## Signs

`ShowDialogueCutscene` is a serializable cutscene with a `DialogueSO` field, so it shows in the cutscene picker. Put it on an Interact Tile for a sign. It only plays the dialogue. With no dialogue set, the cutscene is dropped with an error.

## The text box

`DialogueBox` is the logic, in plain C#: which request is open, which page shows, how many of its letters have appeared, and its `text`, `speakerName`, `icon`, and `blip`. The name and icon are null when there's nothing to show, worked out as in [Speakers](#speakers).

- `Sync(ctx)` opens on a newly posted request at its first page, with no letters shown, and closes once the request is cleared. A finished request that's still posted doesn't reopen it. It returns true when what shows changed.
- `Reveal(ticks)` shows more letters, one per **Ticks Per Character**. It returns true when a blip should play: on a page's first letter, then every **Blip Interval** letters, counting only letters and digits, and at most once per call. Once the page is complete, it advances the indicator's blink instead.
- `Advance(ctx)` shows the rest of the page if letters are still appearing. On a complete page, it turns the page, and on the last page it calls `FinishDialogue` with the highlighted choice, or -1 with none, and closes at once. With the box closed, it does nothing.
- `isChoosing` is true once the last page of a dialogue with choices is complete. `choiceIndex` is the highlighted choice, starting at the first each time a dialogue opens.
- `MoveChoice(delta)` moves the highlight while choosing, stopping at the ends. It returns true if it moved.
- `Cancel(ctx)` finishes with the dialogue's cancel choice and closes, while choosing. With no cancel choice, or before the choices show, it does nothing. It returns true if it closed.
- `position` is the open dialogue's Position, and Bottom while the box is closed.
- `isPageComplete`, `isLastPage`, and `isIndicatorShown` tell the view what to draw. The indicator stays hidden while choosing. The blip is the page speaker's **Text Blip**, then the settings' **Default Blip**, or none.

### Settings

*Create → Grid World → Dialogue Box Settings.* A game's `DialogueBoxSettingsSO`, assigned to its box. With none, the box uses the defaults.

| Field | Default | Meaning |
|---|---|---|
| Ticks Per Character | 2 | Ticks between letters. 0 shows each page at once |
| Blip Interval | 2 | A blip every this many letters. 0 turns blips off |
| Default Blip | none | For a page whose speaker has no blip, or that has no speaker |
| Next Page Indicator | none | Shown when the page is complete and another follows. With none, a small triangle is drawn |
| Last Page Indicator | none | Shown on the last page. With none, the next page indicator is used |
| Indicator Blink Ticks | 30 | Ticks on, then off. 0 keeps it on |

### Rich text

`DialogueTextReveal` reveals rich text without showing its tags. A tag is a `<…>` with no `<` inside it, and never counts as a letter, so it applies at once. A `<` with no closing `>` is a letter. `Build(text, visibleCount, output)` keeps the whole page and hides the letters not shown yet behind `<alpha=#00>`, so lines don't rewrap as letters appear. Colour tags (`color`, `alpha`, `mark`, and `<#…>`) in the hidden part are left out, because they could undo the hiding.

### The view

`DialogueBoxBehaviour` draws it with UI Toolkit, on the `UIDocument` on the same object, built in code: a dark panel with a light border along the bottom of the screen, a name tab across its top-left edge, a 96 px icon left of the text, and the indicator at its bottom right. The tab and the icon hide when they have nothing to show. While choosing, a choices panel sits just above the box's right end, one row per choice, with a triangle cursor on the highlighted one. Its rows are reused between dialogues, and choice text can use rich text but isn't revealed letter by letter. It has a **Settings** field, and an optional **Audio Source** that plays the blip with `PlayOneShot`. With no audio source, there's no sound. The label's text is rebuilt only when the number of letters shown changes.

### Styles

The box's look comes from style sheets. Code only shows and hides parts, sets the icon and indicator images, and switches the two state classes below. Since inline styles beat style sheets, a sheet can't hide a part by accident.

- **The default sheet** is `GridWorld/Dialogue/Resources/GridWorld/DialogueBox.uss`, loaded with `Resources.Load` from `DialogueBoxBehaviour.DefaultStyleSheetPath`, so every box is styled with no setup. If it's missing, the box logs an error and shows unstyled.
- **A game's sheets** go in the box's **Style Sheets** list. They're added after the default, in order, so a rule with the same selector overrides it. There's no way to remove the default, only to override it.
- **Fonts** are set in a game's sheet with `-unity-font-definition: url("...")`, pointing at a TextCore font asset. The default sets none, so the panel theme's font is used.
- **The triangles**, the default indicator and the choice cursor, are drawn in their element's `color`.

| Class | On |
|---|---|
| `gw-dialogue` | The box |
| `gw-dialogue--top` | The box, while showing a Top dialogue. The default moves the box to the top and the choices panel below it |
| `gw-dialogue__icon` | The icon |
| `gw-dialogue__text` | The page's text |
| `gw-dialogue__name-tab`, `gw-dialogue__name` | The name tab and its text |
| `gw-dialogue__indicator` | The advance indicator |
| `gw-dialogue__choices` | The choices panel |
| `gw-dialogue__choice` | A choice row |
| `gw-dialogue__choice--selected` | The highlighted row. The default shows the cursor only on it |
| `gw-dialogue__choice-cursor`, `gw-dialogue__choice-text` | A row's cursor and text |

The names are also constants on `DialogueBoxBehaviour`, such as `TopClass`. A game that needs a different structure, not just a different look, writes its own box.

## In the root

`WorldRootBehaviour` has a `dialogueBox` field and drives it each frame:

1. **`StoreInput`:** while the box is open, an Interact press goes to `dialogueBox.Advance` instead of `world.input`. While it's choosing, each new press of up or down on **Move** goes to `MoveChoice`, and a **Cancel Action** press goes to `Cancel`. Whether the box is open is read once at the start, so a press that closes it never reaches the world on that frame, and can't start the talk again.
2. **Ticks** run as usual. The tick after the box closes, the cutscene carries on.
3. **After the ticks,** `dialogueBox.Sync` opens or closes the box, then `dialogueBox.Reveal` is given the number of ticks that ran. Text speed is in ticks, so pausing the ticks stops the text too.

With no box assigned, the root finishes each dialogue at once and logs a warning, so cutscenes don't hang. A dialogue with choices finishes with its cancel choice, or its first one if it has no cancel choice.

## Test content

Made by Create Test World:

- `TEST_Speaker_Talker` ("Test Talker", a plain face, a `happy` smiling face, and an 880 Hz `TEST_Blip_Talker`) and `TEST_Speaker_Visitor` ("Test Visitor", a yellow face, no blip), with their 16 px `TEST_Icon_*` sprites.
- `TEST_Talker`, a blue definition with `TEST_Speaker_Talker` as its speaker.
- `TEST_Dialogue_Talker`, seven pages, one per case: the definition's speaker, the `happy` expression, the icon hidden, the name hidden, `TEST_Speaker_Visitor` on the page, an unknown `typo` expression, and bold, italic, and coloured words. The `typo` page logs a warning at bake and when shown.
- `TEST_Dialogue_Sign`, one page with no speaker.
- `TEST_Dialogue_Question`, shown at the top, with the choices Yes and No and No as the cancel choice, and its answers `TEST_Dialogue_Yes` and `TEST_Dialogue_No`. `TestQuestionCutscene`, in `Game`, plays the question and then one answer, picked in an `Extend`.
- `TEST_DialogueBoxSettings`, with the defaults, a 440 Hz `TEST_Blip_Default`, and a square `TEST_Indicator_Last`, so the last page looks different. The blips are short square-wave `.wav` files in `7. Audio/Test`, imported uncompressed, because compressing a clip that short can leave it near-silent.
- `TEST_PanelSettings`, and `TEST_UITheme.tss` beside it, because a panel made in code has no theme.
- `TEST_DialogueBox.uss`, which overrides the default sheet: light blue borders and triangles, a blue name tab, and yellow text on the highlighted choice.
- In `TEST_Main`, an audio listener on the camera, and a `TEST_Dialogue Box` object with the `UIDocument`, an `AudioSource`, and `DialogueBoxBehaviour` using the test settings and `TEST_DialogueBox.uss`, assigned to the root. The root's Cancel Action is `UI/Cancel` (Esc).
- In `TEST_a`:
  - **`TEST_a_talker`:** a `TEST_Talker` with the Talk add-on, three tiles left of the player spawn, at (2,5). Its variant `AtLeast(TEST_met_elder)` plays `TEST_Dialogue_Talker_MetElder` once the player has talked to the elder; see [the test world](authoring-areas.md#the-test-world).
  - **`TEST_a_sign`:** an interact tile on the middle of the wall block's right side, at (10,7). Face it from the right.
  - **`TEST_a_question`:** an interact tile on the middle of the wall block's left side, at (8,7), playing `TestQuestionCutscene`. Face it from the left.

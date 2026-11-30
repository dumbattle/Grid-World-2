# Plan: NPC dialogue milestone

Status: the three slices are built and documented: [cutscenes](../cutscenes.md), [interaction](../interaction.md), and [dialogue](../dialogue.md). So are [speakers](../dialogue.md#speakers): a name tab and an icon, each set or hidden on its own, with named expressions. So is [typewriter text](../dialogue.md#the-text-box), with an advance indicator, text blips, and per-game [settings](../dialogue.md#settings). So are [choices](../dialogue.md#choices), which a cutscene branches on in `b.Extend(...)`, and [box styles](../dialogue.md#styles): a default style sheet a game's sheets override, and a top or bottom position per dialogue.

## Next

The milestone's planned work is done. Pick the next milestone from the list below or [open decisions](../open-decisions.md).

## Later, not in this milestone

- a UXML layout for the text box, once something needs to change its structure
- a way to drop the default style sheet, or a position per `PlayDialogue` call, once a game needs them
- `Walk(id, tile)` with pathfinding
- camera steps and the camera lock
- triggers and props
- the `failedMoves` and `stepsCompleted` hooks
- a dialogue queue, if something needs to show dialogue without locking the player
- text variables, auto-advance, and holding to fast-forward, once a game needs them
- pauses at punctuation, and a reveal speed per page or dialogue, once a game needs them
- choices that wrap from the last to the first, a starting choice other than the first, and holding up or down to repeat, once a game needs them
- removing interactions, once something needs it, such as a picked-up hidden item
- `AddAI` and `SetFeatureId` still throw on a duplicate. Consider try-adds, as the interaction adds now do

## Noted in LPE, not changed

`sequence-system.md` calls the queue factory `SequenceQueue.Get()`, but the method is `GetNew()`, in `ChainedSequence.cs`. Fixing it needs your confirmation.

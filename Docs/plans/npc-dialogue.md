# Plan: NPC dialogue milestone

Status: the three slices are built and documented: [cutscenes](../cutscenes.md), [interaction](../interaction.md), and [dialogue](../dialogue.md). So are [speakers](../dialogue.md#speakers): a name tab and an icon, each set or hidden on its own, with named expressions.

## Next, in order

1. **Typewriter text and an advance indicator.** The first press shows the whole page, and the next one advances. A small arrow shows when the page is done. Text sound comes with it: an optional per-speaker blip as letters appear. Rich text tags must not be revealed letter by letter.
2. **Responses.** The box shows choices and writes the pick back to the request. A cutscene branches on it in `b.Extend(...)` with a plain `if`.
3. **Box styles.** Move the box's look into a default `.uss`, with class names a game's own style sheet can override, and fonts set there as TextCore font assets. Box position, top or bottom per dialogue, comes with it. A UXML layout waits until something needs to change the box's structure.

## Later, not in this milestone

- `Walk(id, tile)` with pathfinding
- camera steps and the camera lock
- triggers and props
- the `failedMoves` and `stepsCompleted` hooks
- a dialogue queue, if something needs to show dialogue without locking the player
- text variables, auto-advance, and holding to fast-forward, once a game needs them
- removing interactions, once something needs it, such as a picked-up hidden item
- `AddAI` and `SetFeatureId` still throw on a duplicate. Consider try-adds, as the interaction adds now do

## Noted in LPE, not changed

`sequence-system.md` calls the queue factory `SequenceQueue.Get()`, but the method is `GetNew()`, in `ChainedSequence.cs`. Fixing it needs your confirmation.

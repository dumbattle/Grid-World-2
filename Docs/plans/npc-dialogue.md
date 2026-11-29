# Plan: NPC dialogue milestone

Status: all three slices are built and documented: [cutscenes](../cutscenes.md), [interaction](../interaction.md), and [dialogue](../dialogue.md). What's left here is work deliberately left for later.

## Later, not in this milestone

- `Walk(id, tile)` with pathfinding
- camera steps and the camera lock
- triggers and props
- the `failedMoves` and `stepsCompleted` hooks
- a typewriter text effect
- speaker names and portraits
- a dialogue queue, if something needs to show dialogue without locking the player
- removing interactions, once something needs it, such as a picked-up hidden item
- `AddAI` and `SetFeatureId` still throw on a duplicate. Consider try-adds, as the interaction adds now do

## Noted in LPE, not changed

`sequence-system.md` calls the queue factory `SequenceQueue.Get()`, but the method is `GetNew()`, in `ChainedSequence.cs`. Fixing it needs your confirmation.

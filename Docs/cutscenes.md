# Cutscenes

Scripted sequences that move and turn entities, built from LPE sequences and run once per tick in the cutscene phase. The design rules are in [architecture.md](../.claude/rules/architecture.md#cutscenes-and-dialogue). LPE's sequences are documented in [sequence-system.md](../Unity%20Project/Assets/2.%20Scripts/LPE/Docs/sequence-system.md).

Code: `GridWorld/Cutscenes/`, `Functions/CutsceneFunctions.cs`, `Functions/TeleportFunctions.cs`.

## Writing and starting

A cutscene is a class that implements `ICutscene`:

```cs
public interface ICutscene {
    void Build(CutsceneBuildContext ctx, CutsceneBuilder b);
}
```

- **Fields hold its settings,** such as the entities it acts on. There are no parameters: whoever creates the cutscene gives it what it needs. The same instance can be started many times, so it must not change while running. Anything that changes belongs in its sequences.
- **`CutsceneBuildContext`** can only read (ReadEntityDefinitions, ReadEntities, QueryEntities, ReadAreas, ReadProgress), so a build function describes what happens but can't act. Its steps do the writing.
- **Requesting:** anything with RequestCutscenes calls `RequestCutscene(cutscene)`, which queues it on `cutsceneRequests`. A null cutscene throws.
- **Building:** in the next cutscene phase, `CutsceneSystem` calls `Build` with a fresh `CutsceneBuilder`, so every start gets new sequences built from the state at that moment.

Logs name a cutscene by its type name.

## `CutsceneSystem`

Runs between Spawn and Decision with a `CutsceneSystemContext` (ReadEntities, ManageCutscenes). It doesn't act on the world itself. It hands the steps a `CutsceneContext` (ReadEntities, RequestMove, Teleport, PlayDialogue, PlayFade, RequestUnloads, AdvanceProgress) from `GetStepContext()`, and the build functions the `CutsceneBuildContext` from `GetBuildContext()`. Both are under ManageCutscenes, so that permission grants everything the two contexts allow. Each tick:

1. **Fast forwards cutscenes whose entities were removed,** and ends them. See [Removed entities](#removed-entities).
2. **Starts requests in order.** A request is dropped if:
   - `Build` throws (an error)
   - one of its entities doesn't exist or is already locked (a log)
   - it uses the screen fade while another cutscene holds it (a log)

   Otherwise `BeginCutscene` locks its entities, takes the fade if it uses it, and adds it to `runningCutscenes`.
3. **Advances each running cutscene once,** including ones that started this tick. When one is done, it calls `OnComplete`, and `EndCutsceneAt` unlocks its entities, clears any dialogue it left showing, releases the fade, and removes it.

A cutscene that throws while running is stopped with an error naming it, and its entities are unlocked, so one broken cutscene can't break every tick.

## Locks

The lock is the `scripted` marker store, with values of the empty `Marker` struct. `IsLocked(id)`, under ReadEntities, reads it.

- `PlayerInputSystem` resets the player's hold timer and requests nothing while the player is locked. A held direction counts as a fresh press once the lock ends.
- `AISystem` skips locked entities.
- Movement still runs, so a cutscene moves entities with the same move requests as everything else.
- Despawning an entity removes its lock through the cleanup registry.

Because the cutscene phase runs before Decision, a cutscene's locks hold on the tick it starts, and its entities can decide on the tick it ends.

## `CutsceneBuilder`

A list of steps over an LPE `SequenceQueue`. Every step is added with `playNextImmediate`, so each one starts on the tick the step before it finishes. Each step calls `Lock(id)` for the entity it acts on, and the cutscene locks all of them when it starts.

| Step | What it does |
|---|---|
| `Walk(id, dir, count, run)` | Walks `count` tiles in a straight line, through normal move requests (below) |
| `Face(id, dir)` | Waits until the entity isn't mid-step, then makes a turn-only request. The new facing shows after that tick's movement phase |
| `Teleport(id, tile)` | Teleports at once (below). Logs an error if there's nowhere to land |
| `PlayDialogue(dialogue)` | Locks the player, shows the dialogue, and waits until it's closed. Returns the request, whose `choice` a later `Extend` can branch on. See [Dialogue](dialogue.md#playing-dialogue) |
| `PlayDialogue(dialogue, speakingEntity)` | The same, also locking the speaking entity and showing the speaker on its definition |
| `FadeOut()` | Fades the screen to black, and waits until it's black. See [The screen fade](#the-screen-fade) |
| `FadeIn()` | Fades the screen back in, and waits until it's clear |
| `Wait(ticks)` | The next step starts exactly `ticks` ticks after this one does. It's a `PauseFramesSequence` of `ticks + 1`, because its first tick is the one the step before it finished on |
| `Do(action)` | Runs an action once, with no gap |
| `Parallel(a, b, ...)` | Each lambda is a branch with its own list of steps. The next step starts once every branch is done. LPE's parallel takes two or three sequences, so more branches nest in pairs |
| `Extend((ctx, b) => ...)` | Runs the function with the build context and a new builder when it's reached, so its steps read up-to-date state, then runs them. Its reads are `TryGet`s, which return false for an entity that's been removed |
| `RequestRemoveEntity(id)` | Asks for the entity to be removed at the start of the next tick, with no gap. It doesn't lock the entity. If this cutscene locks it anyway, the removal doesn't fast forward this cutscene |
| `RequestUnloadFeature(featureId)` | The same for any feature. If the feature is an entity this cutscene locks, its removal doesn't fast forward this cutscene either |
| `AdvanceProgress(key, amount = 1)` | Adds to a [progress](world-and-areas.md#progress) value, with no gap. It locks nothing. A bad key or a negative amount throws when the cutscene is built |
| `RaiseProgress(key, n)` | Raises a progress value to `n`, leaving a higher value as it is, with no gap |
| `Lock(id)` | Adds an entity to the lock without a step |
| `Add(sequence)` | Adds any `ISequence`. Call `Lock` for the entities it acts on |

A game adds its own steps as extension methods that call `Lock` and `Add`. The builder doesn't expose the cutscene context, so a game step's sequence gets any context it needs from the game. `cutsceneName` is there for its messages.

Once a cutscene has started, `Lock` throws for an entity it didn't already lock. So a step built in an `Extend` can only act on entities the cutscene locked when it was built. Lock others up front with `b.Lock(id)`.

### Walk

`WalkStepsSequence` sets its destination on its first tick: the entity's tile plus `dir` × `count`. A moving entity's tile is already its step's target, so a walk that starts mid-step counts from there. Each tick:

- While the entity is moving, it does nothing.
- Once it's on the destination, the walk is done.
- Otherwise it requests the next step.

It requests on the tick a step finishes, so steps keep the normal rate. It's done on the tick after its last step's final advance, which is when that step shows as finished. A 2-tile walk at 16 ticks a tile, started on tick 1, starts its steps on ticks 1 and 17 and ends on tick 33.

A walk that goes `TimeoutTicks` (120) ticks without starting a step teleports to its destination and logs a warning.

### Steps on a despawned entity

Walk, Face and Teleport check that their entity still exists. If it doesn't, the step ends at once with a warning, and the cutscene carries on.

## Removed entities

At the start of its run, `CutsceneSystem` checks each running cutscene's locked entities. A cutscene that locks an entity that's gone, whatever removed it, is fast forwarded to its end, completed, and ended, with a log naming it and the entity. A feature's parent controls an entity's lifetime and a lock only its behaviour, so a removal never waits for a cutscene.

Entities a cutscene asked to remove itself, with `RequestRemoveEntity` or `RequestUnloadFeature`, don't count. That cutscene carries on playing normally, so an NPC can walk off and vanish mid-cutscene. They're recorded in `RunningCutscene.removing`.

An error while fast forwarding stops it with an error naming the cutscene, and the cutscene still ends. Ending releases its locks, clears its dialogue, and fades the screen back in if it was left black.

## Fast forwarding

Fast forwarding finishes a cutscene within one call, using LPE's `ISequence.FastForward()`: see [sequence-system.md](../Unity%20Project/Assets/2.%20Scripts/LPE/Docs/sequence-system.md#fast-forwarding). The builder's queue and parallel blocks pass it to their steps, and each step jumps to its end state:

| Step | Fast forwarded |
|---|---|
| Walk | Teleports to its destination, facing the way it walked. Skips if the entity is gone |
| Face | Turns the entity at once. An entity partway through a step lands on that step's tile, since a turn request would be dropped until the step ends |
| Teleport, `Do`, removal requests | Run as normal |
| `Wait` | Ends at once |
| `FadeOut`, `FadeIn` | `SnapFadeTarget` sets the target as already reached. The fade UI jumps there instead of fading |
| `PlayDialogue` | `SkipDialogue` finishes it with the dialogue's cancel choice, or -1 if it has none, and clears it if it's showing. A choice the player already made stays |
| `Extend` | Builds its steps if it hasn't, then fast forwards them |

An `Extend` that adds another `Extend` each time, such as an endless loop, stops after `ExtendSequence.MaxFastForwardDepth` (100) levels with an error, and the rest is skipped. A game's own step that waits on something outside the tick overrides `FastForward` to skip the wait; one that doesn't is called with `Next()` until it's done, and logs an error if it never is.

## The screen fade

A full-screen fade to black, used by doors. Code: `GridWorld/Fade/`, `Functions/ScreenFadeFunctions.cs`.

`world.screenFade` is a `ScreenFadeState`: a `target` (`Clear` or `Black`), whether it's `reached`, and the cutscene that holds it. It starts clear and reached.

- **Steps:** `FadeOut()` and `FadeIn()` add a `FadeSequence`, which sets the target on its first tick (PlayFade), then waits until the UI marks it reached. The cutscene carries on in the tick after that.
- **The fade lock:** a cutscene that calls either step holds the fade, like an entity lock. A second cutscene that uses the fade is dropped with a log while it's held. Cutscenes that don't use it still start. An `Extend` can't add a fade step to a cutscene that wasn't built with one: it throws, and the cutscene is stopped with an error.
- **Ending black:** if a cutscene ends with the screen faded out, the fade is set back to clear and a warning names the cutscene.
- **Snapping:** `SnapFadeTarget` (PlayFade) sets a target as already reached, for fast forwarding.
- **Reading:** `IsFadeHeld` (ManageCutscenes) for starting; `GetFadeTarget`, `IsFadePending`, and `MarkFadeReached` (FadeUI) for the UI.

**`ScreenFadeBehaviour`** needs a `UIDocument`. It builds one full-screen element with the class `gw-fade`, which ignores the mouse. Its Inspector fields are `fadeTicks` (16) and `color` (black). The root calls `Advance(ctx, ticks, scenesReady)` each frame, after the dialogue box and before the scene loader:

- The cover moves toward the target by `ticks / fadeTicks`, and the fade is marked reached when it gets there.
- A target already marked reached that the cover doesn't show yet was snapped, so the cover jumps straight to it.
- Fading in doesn't start until every active area's scene has loaded or failed, so the player never sees an area without its art.
- Give its `UIDocument` a higher sort order than the dialogue box's, so the fade covers the text box too.

With no fade behaviour on the root, a fade finishes at once with a warning.

## Teleporting

`Teleport(id, tile, out landed, facing)`, under Teleport, moves the entity's tile and occupancy at once, leaves it idle, and drops any move request it made this tick. An optional `facing` turns it too.

If the tile holds another entity, or can't be entered from any direction, it lands on the nearest free tile instead. The search goes outward by steps, up to `SearchRange` (8), in a fixed order, so the result is always the same. If there's no free tile in range, it returns false and leaves the entity where it is.

## The test cutscene

`Game/TestFaceAndBackAwayCutscene` holds the player and the target. `TestWorldRootBehaviour` starts one when you face an entity in `TEST_Main` and press `Player/Jump` (Space):

1. The target turns to face the player.
2. Half a second later, both back away 2 tiles together.
3. After a pause, both walk back. The player is behind, so it can trail by a tick.
4. An `Extend` turns the target to face the player from wherever it ended up, if both still exist.

Pressing `Player/Attack` (Enter) mid-cutscene removes the target, which fast forwards the cutscene.

`Game/TestFadeCutscene` is the interaction of the fader NPC in `TEST_a`, two tiles right of and below the spawn. It fades out, turns the NPC away and back while the screen is black, and fades in. Removing the NPC with `Player/Attack` while the screen is black snaps the screen back to clear.

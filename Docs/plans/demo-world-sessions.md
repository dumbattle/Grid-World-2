# Demo world: session log

A few lines per session on how the [demo world](demo-world.md) work went, so effective workflows can be spotted and settled. A pattern that holds across sessions is proposed for the `/build-area` skill or the rules, with approval. Newest first.

Each entry: what was done, how it went, what worked, and what to change.

## 2026-12-09: section 1 outline, and the first Demo pieces

- **Done:** agreed a seven-step workflow per section, outlined section 1 (the village), added the `DEMO_` prefix rule, and built the `Demo` and `Demo.Tests` assemblies with `ProgressIs`, `ConditionalCutscene`, `QuestionCutscene`, and `GateCutscene`, 23 tests passing.
- **How:** the developer proposed outline, layout, build, scripts. Reordered so scripts come before the build, since records need the cutscene classes to exist, with the art list ending the layout step. Then outline in chat, approved, recorded once. Scripts implemented after a short check that GridWorld's public API was enough to test from a separate assembly.
- **Worked:**
  - Recording the outline once, after approval, with the open choices settled by the leans.
  - A Demo test world built only on public API: it proves the framework is usable from outside, and real cutscenes run through the real phases.
  - The tests caught a lost turn: a `Face` then a `Walk` on the same tick keeps only the walk, since the latest move request wins.
- **Change:**
  - The Test Runner's results don't reach the Editor log, so a failure needs the developer to paste it. Ask for the failing test's name and message along with the count.
  - Commands that `cd` moved the working directory between calls. Use absolute paths.

## 2026-12-09: asset files, and designing the world

- **Done:** slice 1, asset files, built, documented, and pushed. The demo world designed: plot, eight gates, Demo mechanics, and four core changes to propose.
- **How:** for asset files, plan, then implement, then the developer compiles and runs the tests in the Editor, then docs after approval, then commit. The world design was worked out over several rounds of discussion, each grounded in a quick look at the code, and recorded when asked.
- **Worked:**
  - Checking the code before claiming what's possible. Cutscene contexts turned out unable to read tiles, the `failedMoves` hook turned out unbuilt, and AI and progress conditions turned out open to a separate assembly, each changing the design.
  - The developer's pushback simplified designs: ice went from a game tile bit with its own system, to triggers, to an ice field feature.
  - Keeping core changes separate and listed, so the Demo work can start without them.
- **Change:**
  - Editing C# through generated Python scripts caused a compile error, where an escaped `\n` became a real line break inside a string, and some retries. Use direct edits for C# content.
  - The plan file was revised four times in one session. Record once a design settles, rather than after each round.

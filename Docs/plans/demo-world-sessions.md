# Demo world: session log

A few lines per session on how the [demo world](demo-world.md) work went, so effective workflows can be spotted and settled. A pattern that holds across sessions is proposed for the `/build-area` skill or the rules, with approval. Newest first.

Each entry: what was done, how it went, what worked, and what to change.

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

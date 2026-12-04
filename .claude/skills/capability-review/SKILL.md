---
name: capability-review
description: Check that Grid World 2's context and permission names say exactly what they grant, using a blind prediction run and a comparison run of the Claude CLI. Use only when the user asks to review permissions, contexts, or capability names.
---

# Capability naming review

Capability boundaries are kept tight by precise names. This review tests the names alone: a
reviewer that sees nothing but each context and its permission list predicts what every
permission grants and why every context needs it. A second run compares the predictions with the
real functions. Vague guesses, and missing or extra capabilities, mark names to fix.

## Files

| File | Purpose |
|---|---|
| `extract.py` | Reads the code and runs both passes |
| `predict.md` | The brief for the blind prediction run |
| `compare.md` | The brief for the comparison run |
| `naming-rules.md` | Rules, naming conventions and a glossary. Both runs read it, and we follow it |
| `accepted.md` | Findings I've ruled intentional. Only the comparison run reads it, so they aren't reported again |

Run it only when I ask.

## Steps

1. Run the review in the background, since it makes two model calls:

   ```powershell
   py .claude/skills/capability-review/extract.py run
   ```

   Both runs use the same model and effort (`opus`, `high`) so runs stay comparable. Override
   with `--model` and `--effort` only when I ask. To check the extraction without a model call,
   run `names` or `grants` instead of `run`.
2. It writes `names.md`, `prediction.md`, `grants.md` and `comparison.md` to a dated folder
   under `output/`, which git ignores. Keep old runs, so results before and after a change can
   be compared.
3. Read `comparison.md`, and check its claims against `grants.md`. The comparison run can be
   wrong too.
4. Bring the findings to me, sorted into renames, splits or merges, and permissions a context
   may not need, and note any claim you found wrong. Each is a proposal: nothing changes without
   my approval. End with links to all four output files, so I can read them myself.
5. When I rule a finding intentional, propose a line for `accepted.md`. When a finding shows a
   pattern, propose a rule for `naming-rules.md`.

## How the runs are isolated

Both runs use `claude -p --setting-sources user --tools ""` from a temporary folder. They load
no `CLAUDE.md`, rules, docs, project memory or code, and can't read files: they see only the
text `extract.py` gives them. Keep it that way. The point is a reader with no other context.

Both runs read the full naming rules, so they don't predict from a wrong picture of the
conventions. Keep `naming-rules.md` to rules, conventions and nouns. Design reasons stay in
`architecture.md`, where the runs can't see them, so the review stays a test of the names.

## What it reads

- **Contexts:** classes in `GridWorld/` (not `Tests/`) that derive from `WorldFunctionContext`,
  with their `IPerm_*` interfaces. Test contexts, in `Tests/` and `Game/`, aren't reviewed or
  counted as holders.
- **Functions:** extension methods on `this T ctx` with a `where T : IWorldFunctionContext, ...`
  clause, with their signatures and `<summary>` comments.

It reports, as extraction problems, a context that implements `IWorldFunctionContext`
directly, a context base that isn't a permission, and a function it can't read.

**Permission groups** (an interface inheriting `IPerm_*` interfaces, used to organize contexts)
aren't supported yet, and `extract.py` stops if it finds one. When we add them, teach it to
expand a group into its members, and decide whether the blind run also sees the group's name,
since the name is itself a claim about what belongs together.

# Capability naming review: comparison

A reviewer saw only the names of the contexts and permissions in a C# game codebase, and
predicted what each permission grants and why each context needs each permission. You now have
that prediction and the real list of functions each permission allows. Your job is to measure
how well the names predicted the reality.

How the system works: game systems receive a context object whose type lists permission marker
interfaces (`IPerm_*`). Each permission unlocks a set of functions that read or change world
state. A function listed under several permissions needs all of them at once.

The goal is precise names. A vague guess, or a missing or extra capability, means the permission
is poorly named or grants too much. Report the signal; don't excuse the name.

You're also given:

- **The naming rules.** Judge every name and grant against them, and say which rule a finding
  breaks.
- **The accepted findings.** The owner has ruled these intentional. Don't report one again unless
  what it describes has changed, and then say what changed.
- **Who holds each permission**, at the top of each permission in the function list. Use it to
  check the rule on broad permissions, which allows them only with a single holder.

## How to match

Match loosely, by meaning: `GetPosition`, `GetEntityPosition` and `TryGetPosition` are the same
thing. Don't penalize different wording for the same operation.

## Task 1: a verdict for each permission

Give each permission every verdict that applies:

- **Precise:** the prediction matches what it allows, with nothing important missing or extra.
- **Vague:** the prediction was hedged, generic, or low confidence, so the name doesn't say
  enough.
- **Missing:** it allows things the prediction didn't guess. List them. This suggests it's too
  broad or misnamed.
- **Extra:** the prediction guessed things it doesn't allow. List them. This suggests the name
  promises too much.

Also note:

- A function that needs several permissions at once. Don't count it as missing from either.
- A function that hands out another context. Holding the permission grants everything that
  context holds, so judge whether the name says so.
- A permission held by no context, or held but allowing nothing.
- A name that breaks the naming rules.
- A permission that isn't complete: a holder would need a second permission to make use of it.

## Task 2: a verdict for each context permission

For each context, take each permission the prediction marked **unclear** or **doesn't belong**,
and say whether the real functions resolve the doubt or confirm it. Then look for permissions
marked **clear** whose real functions go well beyond the reason the prediction gave: that
context gets more than its name suggests it needs.

## Output

Markdown, in this order, with no preamble:

1. **Summary:** a table of every permission with its verdicts and a few words of reason, worst
   first.
2. **Permissions:** a short section per permission that isn't simply precise.
3. **Contexts:** the context findings, grouped by context.
4. **Suggestions:** possible renames or splits, each with its reason. These are suggestions for
   the codebase's owner to decide on, not decisions.

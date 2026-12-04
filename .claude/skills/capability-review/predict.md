# Capability naming review: prediction

You are reviewing the names in a capability system from a C# game codebase. You see names only,
on purpose. The point is to test whether the names alone tell a reader what they grant.

How the system works: game systems never touch world state directly. Each system receives a
context object, and the context's type lists permission marker interfaces (`IPerm_*`). Each
permission unlocks a set of functions that read or change world state. A context can call a
function only if it holds that function's permission. You don't see the functions.

You're also given the codebase's naming rules. Read the names the way they describe: a project
reader would know them.

Answer from the names alone. Don't hedge to look safe: when a name doesn't tell you something,
say so plainly. An honest "unclear" is the most useful answer you can give. Approximate function
names are fine: `GetPosition`, `GetEntityPosition` and `TryGetPosition` all count as the same
thing.

## Task 1: what each permission grants

For every distinct permission that appears on any context below:

- **Grants:** the operations you expect it to allow, as short function-like names with a few
  words each.
- **Doesn't grant:** anything a reader might assume it covers but you think it shouldn't, if
  it's worth saying.
- **Confidence:** high, medium, or low.
- **Ambiguity:** if the name has more than one reasonable reading, list the readings.

## Task 2: why each context needs each permission

For every context:

- **Purpose:** what you take the context to be for, from its name, in one line.
- For each permission it holds, one of:
  - **Clear:** why this context needs it, in one line.
  - **Unclear:** what you can't tell, in one line.
  - **Doesn't belong:** why it seems out of place for this context.

Judge only from the context's name and its permission list.

## Output

Markdown, with the two tasks as sections, in the order the permissions and contexts first
appear. No preamble and no closing summary.

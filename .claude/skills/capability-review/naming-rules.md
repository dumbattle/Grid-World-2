Naming conventions and rules for contexts and permissions. Both review passes read it, and so do
we when naming or changing one. Design reasons stay out of it.

## Rules

1. **Complete:** a permission covers everything needed to finish its task. A context never needs
   a second permission to make use of the first.
2. **Broad but single-holder:** a broad permission named for one system, such as
   `IPerm_ManageCutscenes` or `IPerm_Rendering`, is fine when exactly one context holds it.
3. **Reading versus finding:** a function that returns an identity the caller didn't have, such
   as an entity, an area, or a list of them, is a `Query<Thing>`. A function that returns data
   about something the caller passed in, whether an entity, a tile or an area, is a
   `Read<Thing>`.
4. **Cleanup comes with the action:** undoing or cleaning up what a permission does is implied by
   it, and needn't show in its name. The exception is a phase boundary: when adding and removing
   run in different phases, they get separate permissions, such as `IPerm_LoadFeatures` and
   `IPerm_UnloadFeatures`, so neither phase can do the other's work.

## Permission names

A permission is named `IPerm_<Verb><Subject>`. The verb says what kind of access it grants, and
the subject says which state it covers.

| Verb | Grants |
|---|---|
| Read | Returning data about something the caller passed in. Nothing it returns can be used to change state. |
| Query | Returning identities the caller didn't have: listing things, or finding them by tile, ID or component. |
| Write | Adding entries to the subject. |
| Clear | Emptying the subject. |
| Request | Asking for something that another system carries out later. |
| Resolve | Carrying out the subject's queued requests. |
| Manage | Everything one system needs to run the subject. Held by that system's context only. |
| Play | Starting the subject and waiting on it, from inside the world. |
| Initialize | Building the subject once, before play starts. |
| Spawn / Despawn | Creating or removing the subject while playing. |
| Load / Unload | Adding or removing a feature's state as its area loads and unloads. |
| Update | Changing the subject's state as play goes on. |

Two kinds of permission are named for a system instead of a verb, and each is held by that
system's context only:

- `IPerm_<System>UI`: everything the on-screen part of a system needs, for code outside the tick,
  such as `IPerm_DialogueUI`.
- `IPerm_Rendering`: everything drawing the world needs, held by the render context.

## Context names

A context is named for the system or phase that receives it: `<System>Context` or
`<Phase>PhaseContext`. A `UIContext` is used by code outside the tick, such as the screen.

## Glossary

| Noun | Meaning |
|---|---|
| World | All game state for the overworld. |
| Tile | One cell of the world's grid. |
| Area | A rectangular, hand-authored part of the world. Areas are active or inactive. |
| Entity | Anything that stands on a tile: the player, NPCs, mobs. |
| Definition | The authored data an entity was created from. |
| Step | An entity's move from one tile to the next, lasting several ticks. |
| Tick | One fixed update of the game logic. |
| Phase | One stage of a tick. |
| Cutscene | A scripted sequence that acts on the world. |
| Trigger | Tiles that start a cutscene when stepped on. |
| Interaction | What happens when the player faces something and presses interact. |
| Dialogue | Text shown in a text box. |
| Fade | Fading the screen to a color and back. |
| Camera | What the screen shows of the world. |
| Player control | The player's held and pressed input. |

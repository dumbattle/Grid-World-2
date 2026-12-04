Findings the owner has ruled intentional. Only the comparison pass reads this. Don't report an
entry again unless what it describes has changed.

- `IPerm_PlayDialogue` allows `ClearDialogue`: removing your own dialogue is part of playing it.
- `IPerm_SpawnEntities` covers setting up an entity after spawning it (AI, dialogue, interaction,
  feature ID): setup is part of spawning, so a separate permission would never be held alone.
- `IPerm_DespawnEntities` is held by no context: it's kept until a system needs it.

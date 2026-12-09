using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    [Serializable]
    public sealed class NpcTalkData : NpcAddonData {
        [SerializeField] DialogueSO dialogue;
        [SerializeField] List<TalkVariant> variants = new();

        /// <summary>What the NPC says when none of its variants holds.</summary>
        public DialogueSO talkDialogue => dialogue;
        public IReadOnlyList<TalkVariant> talkVariants => variants;

        public NpcTalkData(DialogueSO dialogue, params TalkVariant[] variants) {
            this.dialogue = dialogue;
            this.variants = new List<TalkVariant>(variants);
        }

        public override void Load(FeatureLoadContext ctx, AreaDataSO area, EntityID id, string npc) {
            if (dialogue == null) {
                throw new InvalidOperationException($"{npc} has a talk add-on with no dialogue. Rebake the area.");
            }
            if (dialogue.pageCount == 0) {
                throw new InvalidOperationException($"{npc} has a talk add-on whose dialogue '{dialogue.name}' has no pages.");
            }
            // Checked whatever the progress, so the load check finds variants that can't hold yet.
            for (int i = 0; i < variants.Count; i++) {
                string error = variants[i] == null ? "It's empty." : variants[i].FindError();
                if (error != null) {
                    throw new InvalidOperationException($"{npc} has a bad talk variant {i + 1}. {error}");
                }
            }

            if (!ctx.TryAddEntityInteraction(id, new TalkCutscene(id, variants))) {
                throw new InvalidOperationException($"Area '{area.areaId}' gives {id} a second interaction. An entity can have only one.");
            }
            ctx.AddDialogue(id, dialogue);
        }
    }
}

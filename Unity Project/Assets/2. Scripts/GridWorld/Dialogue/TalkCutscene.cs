using System;
using System.Collections.Generic;
using LPE;

namespace GridWorld {
    /// <summary>
    /// A talking NPC's interaction: it turns to the player, then plays the first of its variants whose
    /// condition holds, or its <c>dialogue</c> component if none does, spoken by the NPC.
    /// The dialogue is chosen when the cutscene is built, so it changes as soon as progress or the
    /// component does.
    /// </summary>
    public class TalkCutscene : ICutscene {
        static readonly TalkVariant[] noVariants = new TalkVariant[0];

        readonly EntityID npc;
        readonly IReadOnlyList<TalkVariant> variants;

        /// <param name="variants">Checked first, in order. Every condition must be valid.</param>
        public TalkCutscene(EntityID npc, IReadOnlyList<TalkVariant> variants = null) {
            this.npc = npc;
            this.variants = variants ?? noVariants;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (!ctx.TryGetTile(npc, out var npcTile)) {
                throw new InvalidOperationException($"{npc} doesn't exist.");
            }
            if (!TryChooseVariant(ctx, out var dialogue) && !ctx.TryGetEntityDialogue(npc, out dialogue)) {
                throw new InvalidOperationException($"{npc} has no dialogue.");
            }
            var player = ctx.GetPlayer();
            if (!ctx.TryGetTile(player, out var playerTile) || !ctx.TryGetFacing(player, out var playerFacing)) {
                throw new InvalidOperationException("The world has no player to talk to.");
            }

            // Null if they aren't side by side, such as when the NPC was reached across a counter.
            var toPlayer = Direction4.FromVector2Int(playerTile - npcTile) ?? playerFacing.Reverse();
            b.Face(npc, toPlayer);
            b.PlayDialogue(dialogue, npc);
        }

        bool TryChooseVariant(CutsceneBuildContext ctx, out DialogueSO dialogue) {
            foreach (var variant in variants) {
                if (variant.condition.Holds(ctx)) {
                    dialogue = variant.variantDialogue;
                    return true;
                }
            }
            dialogue = null;
            return false;
        }
    }
}

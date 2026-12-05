using System;
using LPE;

namespace GridWorld {
    /// <summary>
    /// A talking NPC's interaction: it turns to the player, then plays its <c>dialogue</c> component,
    /// spoken by the NPC.
    /// The dialogue is read when the cutscene is built, so changing the component changes what it says.
    /// </summary>
    public class TalkCutscene : ICutscene {
        readonly EntityID npc;

        public TalkCutscene(EntityID npc) {
            this.npc = npc;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (!ctx.TryGetTile(npc, out var npcTile)) {
                throw new InvalidOperationException($"{npc} doesn't exist.");
            }
            if (!ctx.TryGetEntityDialogue(npc, out var dialogue)) {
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
    }
}

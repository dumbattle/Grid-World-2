using System;
using GridWorld;
using LPE;

namespace Demo {
    // Steps the Demo cutscenes share.
    static class DemoSteps {
        // The entity of a typed feature that must be loaded, such as the NPC whose interaction is running.
        public static EntityID FindNpc(CutsceneBuildContext ctx, string featureId, string cutscene) {
            if (!ctx.TryGetEntity(featureId, out var npc)) {
                throw new InvalidOperationException($"{cutscene} names NPC '{featureId}', which isn't loaded.");
            }
            return npc;
        }

        // Turns the NPC to the player, as a talking NPC does.
        public static void FacePlayer(CutsceneBuildContext ctx, CutsceneBuilder b, EntityID npc) {
            var player = ctx.GetPlayer();
            if (!ctx.TryGetTile(npc, out var npcTile) || !ctx.TryGetTile(player, out var playerTile) || !ctx.TryGetFacing(player, out var playerFacing)) {
                return;
            }
            // Null if they aren't side by side, such as across a counter.
            var toPlayer = Direction4.FromVector2Int(playerTile - npcTile) ?? playerFacing.Reverse();
            b.Face(npc, toPlayer);
        }
    }
}

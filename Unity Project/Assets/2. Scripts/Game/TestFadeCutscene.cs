using System;
using GridWorld;
using LPE;
using UnityEngine;

namespace Game {
    /// <summary>
    /// The fader's interaction. The screen fades out, the NPC turns away and back while it's black,
    /// and the screen fades in. Removing the NPC while it's black fast forwards the cutscene, so the
    /// screen snaps back to clear.
    /// </summary>
    [Serializable]
    public class TestFadeCutscene : ICutscene {
        const int DarkTicks = 120;

        [Tooltip("The feature ID of the NPC that fades.")]
        [SerializeField] string npcId = "";

        public TestFadeCutscene() { }

        public TestFadeCutscene(string npcId) {
            this.npcId = npcId;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (!ctx.TryGetEntity(npcId, out var npc)) {
                throw new InvalidOperationException($"No entity has the feature ID '{npcId}'.");
            }
            var player = ctx.GetPlayer();
            if (!ctx.TryGetTile(npc, out var npcTile)
                    || !ctx.TryGetTile(player, out var playerTile)
                    || !ctx.TryGetFacing(player, out var playerFacing)) {
                throw new InvalidOperationException("The world has no player.");
            }
            // Null if they aren't side by side, such as when the NPC was reached across a counter.
            var toPlayer = Direction4.FromVector2Int(playerTile - npcTile) ?? playerFacing.Reverse();

            b.Lock(player);
            b.Face(npc, toPlayer);
            b.FadeOut();
            b.Face(npc, toPlayer.Reverse());
            b.Wait(DarkTicks);
            b.Face(npc, toPlayer);
            b.FadeIn();
        }
    }
}

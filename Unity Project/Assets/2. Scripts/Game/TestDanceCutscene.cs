using System;
using GridWorld;

namespace Game {
    /// <summary>A tile interaction with no NPC: the player spins twice on the spot.</summary>
    [Serializable]
    public class TestDanceCutscene : ICutscene {
        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            var player = ctx.GetPlayer();
            if (!ctx.TryGetFacing(player, out var facing)) {
                throw new InvalidOperationException("The world has no player to dance.");
            }
            TestSpin.Add(b, player, facing, 8, 6);
        }
    }
}

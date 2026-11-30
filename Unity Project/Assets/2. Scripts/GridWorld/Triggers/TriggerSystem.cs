namespace GridWorld {
    /// <summary>
    /// Runs in the cutscene phase, before <see cref="CutsceneSystem"/>. For each step the player
    /// finished last tick, starts the trigger on the tile it landed on, if there is one. A locked
    /// player never fires triggers, so a cutscene can walk the player across them. If the cutscene
    /// can't start, nothing happens, and the trigger fires again on the next landing.
    /// </summary>
    public class TriggerSystem {
        public void Run(TriggerContext ctx) {
            var player = ctx.GetPlayer();
            if (!player.IsValid() || ctx.IsLocked(player)) {
                return;
            }

            var steps = ctx.GetStepsCompleted();
            for (int i = 0; i < steps.Count; i++) {
                var step = steps[i];
                if (step.entity == player && ctx.TryGetTriggerAt(step.to, out var cutscene)) {
                    ctx.RequestCutscene(cutscene);
                }
            }
        }
    }
}

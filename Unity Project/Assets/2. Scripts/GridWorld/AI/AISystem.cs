using System.Collections.Generic;
using LPE;

namespace GridWorld {
    /// <summary>
    /// Runs each entity's AI in the decision phase, skipping entities partway through a step or locked
    /// by a cutscene, and entities in inactive areas unless their AI opts out of pausing.
    /// </summary>
    public class AISystem {
        List<EntityID> entities = new List<EntityID>();

        public void Run(AIContext ctx) {
            entities.Clear();
            ctx.CollectAIEntities(entities);

            for (int i = 0; i < entities.Count; i++) {
                var id = entities[i];
                if (!ctx.TryGetStepState(id, out var state) || state == StepState.Moving || ctx.IsLocked(id)) {
                    continue;
                }
                if (!ctx.TryGetAI(id, out var ai) || !ctx.TryGetTile(id, out var tile)) {
                    continue;
                }
                if (ai.pausesWhenInactive && !ctx.IsInActiveArea(tile)) {
                    continue;
                }
                ai.Decide(ctx, id);
            }
        }
    }
}

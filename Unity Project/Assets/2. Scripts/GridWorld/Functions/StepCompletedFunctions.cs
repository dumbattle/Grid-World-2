using System.Collections.Generic;
using LPE;

namespace GridWorld {
    public static class StepCompletedFunctions {
        /// <summary>The steps that finished last tick, in the order movement advanced them.</summary>
        public static IReadOnlyList<StepCompleted> GetStepsCompleted<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ReadStepsCompleted {
            return ctx.data.stepsCompleted;
        }

        /// <summary>Records the entity's step if it's now finished. Call it once, on the tick it finishes.</summary>
        public static void RecordStepIfFinished<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_ResolveMovement {
            var data = ctx.data;
            var step = data.components.step.Get(id);
            if (step.state == StepState.Finished) {
                data.stepsCompleted.Add(new StepCompleted(id, step.from, step.to));
            }
        }

        /// <summary>
        /// Clears last tick's steps. The movement phase does this before recording new ones, after
        /// the cutscene phase has read them.
        /// </summary>
        public static void ClearStepsCompleted<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ResolveMovement {
            ctx.data.stepsCompleted.Clear();
        }
    }
}

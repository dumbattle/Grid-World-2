using System.Collections.Generic;
using LPE;

namespace GridWorld {
    public static class AIFunctions {
        /// <summary>Fills the list with every entity that has an <c>ai</c> component.</summary>
        public static void CollectAIEntities<T>(this T ctx, List<EntityID> entities)
                    where T : IWorldFunctionContext, IPerm_QueryEntities {
            foreach (var pair in ctx.data.components.ai) {
                entities.Add(pair.Key);
            }
        }

        /// <summary>False once the entity has been despawned, or if it has no AI.</summary>
        public static bool TryGetAI<T>(this T ctx, EntityID id, out EntityAI ai)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.ai.TryGet(id, out ai);
        }
    }
}

using LPE;

namespace GridWorld {
    public static class DefinitionFunctions {
        /// <summary>False once the entity has been despawned.</summary>
        public static bool TryGetDefinition<T>(this T ctx, EntityID id, out EntityDefinitionSO definition)
                    where T : IWorldFunctionContext, IPerm_ReadEntityDefinitions {
            return ctx.data.components.definition.TryGet(id, out definition);
        }
    }
}

using LPE;

namespace GridWorld {
    public static class DefinitionFunctions {
        public static EntityDefinitionSO GetDefinition<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_ReadEntityDefinitions {
            return ctx.data.components.definition.Get(id);
        }
    }
}

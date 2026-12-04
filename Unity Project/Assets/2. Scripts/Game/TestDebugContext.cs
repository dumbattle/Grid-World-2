using GridWorld;

namespace Game {
    public class TestDebugContext : WorldFunctionContext
                                  , IPerm_ReadEntities
                                  , IPerm_QueryEntities
                                  , IPerm_DespawnEntities
                                  , IPerm_RequestCutscenes { }
}

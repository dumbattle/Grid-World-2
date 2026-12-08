namespace GridWorld {
    /// <summary>What a cutscene can read while it's built. Its steps do the writing.</summary>
    public class CutsceneBuildContext : WorldFunctionContext
                                      , IPerm_ReadEntityDefinitions
                                      , IPerm_ReadEntities
                                      , IPerm_QueryEntities
                                      , IPerm_ReadAreas
                                      , IPerm_ReadProgress { }
}

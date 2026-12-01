namespace GridWorld {
    /// <summary>What a cutscene can read while it's built. Its steps do the writing.</summary>
    public class CutsceneBuildContext : WorldFunctionContext
                                      , IPerm_ReadDefinitions
                                      , IPerm_ReadEntities
                                      , IPerm_ReadTiles
                                      , IPerm_ReadAreas { }
}

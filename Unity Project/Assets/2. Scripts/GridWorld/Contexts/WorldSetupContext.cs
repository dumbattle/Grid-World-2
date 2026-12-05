namespace GridWorld {
    /// <summary>
    /// Builds the world before the first tick, including world feature registration. Don't use it
    /// during the phases.
    /// </summary>
    public class WorldSetupContext : WorldFunctionContext
                                   , IPerm_InitializeWorld
                                   , IPerm_QueryEntities
                                   , IPerm_ReadTileAccess
                                   , IPerm_ReadAreas
                                   , IPerm_SpawnEntities
                                   , IPerm_LoadFeatures { }
}

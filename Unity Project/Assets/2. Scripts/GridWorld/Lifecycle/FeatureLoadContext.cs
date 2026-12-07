namespace GridWorld {
    /// <summary>
    /// The spawn phase's context: areas load their features through it, handed out by
    /// <see cref="AreaLoadingContext"/>, and spawn zones tick with it. It can add
    /// features and their state, but never remove them.
    /// </summary>
    public class FeatureLoadContext : WorldFunctionContext
                                    , IPerm_ReadTileAccess
                                    , IPerm_ReadEntities
                                    , IPerm_QueryEntities
                                    , IPerm_QueryFeatures
                                    , IPerm_ReadAreas
                                    , IPerm_ReadCamera
                                    , IPerm_SpawnEntities
                                    , IPerm_QuerySpawnZones
                                    , IPerm_LoadFeatures { }
}

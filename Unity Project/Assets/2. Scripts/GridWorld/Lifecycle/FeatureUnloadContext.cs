namespace GridWorld {
    /// <summary>
    /// The despawn phase's context: it resolves unload requests, and parents unload their features
    /// through it. It's the only framework context that can unload features or despawn.
    /// </summary>
    public class FeatureUnloadContext : WorldFunctionContext
                                      , IPerm_ReadEntities
                                      , IPerm_QueryFeatures
                                      , IPerm_UnloadFeatures
                                      , IPerm_DespawnEntities { }
}

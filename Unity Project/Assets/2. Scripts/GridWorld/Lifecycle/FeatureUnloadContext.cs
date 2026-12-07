namespace GridWorld {
    /// <summary>
    /// What parents unload their features through, handed out by <see cref="AreaUnloadingContext"/>
    /// in the despawn phase. It's the only framework context that can unload features or despawn.
    /// </summary>
    public class FeatureUnloadContext : WorldFunctionContext
                                      , IPerm_ReadEntities
                                      , IPerm_QueryFeatures
                                      , IPerm_UnloadFeatures
                                      , IPerm_DespawnEntities { }
}

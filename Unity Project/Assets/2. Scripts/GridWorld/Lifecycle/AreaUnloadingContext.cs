namespace GridWorld {
    /// <summary>
    /// What <see cref="FeatureLifecycleSystem"/> uses in the despawn phase to unload inactive areas
    /// and resolve unload requests. It hands parents a <see cref="FeatureUnloadContext"/> to unload
    /// their features through, and marks areas unloaded, but never removes features itself.
    /// </summary>
    public class AreaUnloadingContext : WorldFunctionContext
                                      , IPerm_ReadAreas
                                      , IPerm_QueryAreas
                                      , IPerm_QueryFeatures
                                      , IPerm_MarkAreasUnloaded
                                      , IPerm_ManageUnloads { }
}

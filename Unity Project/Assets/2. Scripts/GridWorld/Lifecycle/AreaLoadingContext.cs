namespace GridWorld {
    /// <summary>
    /// What <see cref="FeatureLifecycleSystem"/> uses in the spawn phase to load active areas. It
    /// hands each area a <see cref="FeatureLoadContext"/> to load its features through, and marks
    /// the area loaded, but never adds features itself.
    /// </summary>
    public class AreaLoadingContext : WorldFunctionContext
                                    , IPerm_ReadAreas
                                    , IPerm_QueryAreas
                                    , IPerm_QueryFeatures
                                    , IPerm_MarkAreasLoaded
                                    , IPerm_ManageLoads { }
}

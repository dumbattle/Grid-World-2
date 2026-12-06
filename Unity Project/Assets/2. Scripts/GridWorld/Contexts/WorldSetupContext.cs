namespace GridWorld {
    /// <summary>
    /// Builds the world before the first tick: its areas, random seed, and view size. Features load
    /// through <see cref="FeatureLoadContext"/>. Don't use it during the phases.
    /// </summary>
    public class WorldSetupContext : WorldFunctionContext
                                   , IPerm_InitializeWorld { }
}

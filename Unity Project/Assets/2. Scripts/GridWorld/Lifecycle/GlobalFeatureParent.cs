namespace GridWorld {
    /// <summary>
    /// The parent of features that never unload. For now that's only the player's, which can't be
    /// removed, so it refuses every unload.
    /// </summary>
    public class GlobalFeatureParent : IFeatureParent {
        public string generatedIdPrefix => "global";

        public bool TryUnloadChild(FeatureUnloadContext ctx, LoadedFeature child) {
            return false;
        }
    }
}

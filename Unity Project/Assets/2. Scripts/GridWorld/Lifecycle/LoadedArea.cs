namespace GridWorld {
    /// <summary>The parent of the features loaded from one area's records.</summary>
    public class LoadedArea : IFeatureParent {
        public string areaId { get; }
        public string generatedIdPrefix => areaId;

        public LoadedArea(string areaId) {
            this.areaId = areaId;
        }

        public bool TryUnloadChild(FeatureUnloadContext ctx, LoadedFeature child) {
            if (child.parent != this) {
                return false;
            }
            child.Unload(ctx);
            return true;
        }
    }
}

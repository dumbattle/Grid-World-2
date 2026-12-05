namespace GridWorld {
    /// <summary>
    /// What a loaded feature belongs to: an area, the global parent, or another feature, such as a
    /// spawn zone for its mobs. It's the only thing that unloads its children, and it decides what
    /// that means.
    /// </summary>
    public interface IFeatureParent {
        /// <summary>Starts the generated IDs of its children, such as <c>meadow</c> in <c>meadow#12</c>.</summary>
        string generatedIdPrefix { get; }

        /// <summary>
        /// Unloads <paramref name="child"/> with <see cref="LoadedFeature.Unload"/>. False if it
        /// isn't this parent's child, or this parent refuses.
        /// </summary>
        bool TryUnloadChild(FeatureUnloadContext ctx, LoadedFeature child);
    }
}

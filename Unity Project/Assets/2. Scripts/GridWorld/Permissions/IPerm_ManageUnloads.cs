namespace GridWorld {
    /// <summary>
    /// Takes the queued unload requests, and hands out the <see cref="FeatureUnloadContext"/> that
    /// parents unload their features through, so holding it grants everything that context allows.
    /// </summary>
    public interface IPerm_ManageUnloads { }
}

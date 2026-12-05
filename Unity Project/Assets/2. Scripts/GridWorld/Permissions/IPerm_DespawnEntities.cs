namespace GridWorld {
    /// <summary>
    /// Despawning entities, and resolving removal requests by reading each entity's owner. Only an
    /// entity's owner despawns it, so only the despawn phase holds this.
    /// </summary>
    public interface IPerm_DespawnEntities { }
}

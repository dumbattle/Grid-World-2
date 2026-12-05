using LPE;

namespace GridWorld {
    /// <summary>A feature that is one entity, such as a baked NPC, a mob, or the player. Unloading it despawns the entity.</summary>
    public class LoadedEntity : LoadedFeature {
        public EntityID entity { get; internal set; } = EntityID.INVALID;

        public override bool TryGetEntity(out EntityID id) {
            id = entity;
            return id.IsValid();
        }

        protected override void OnUnload(FeatureUnloadContext ctx) {
            // Tests can despawn an entity directly, skipping its feature.
            if (ctx.EntityExists(entity)) {
                ctx.Despawn(entity);
            }
        }
    }
}

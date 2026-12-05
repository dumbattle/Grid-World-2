using System;
using LPE;

namespace GridWorld {
    /// <summary>
    /// Something in the world that loads and unloads, from a baked record or created at runtime,
    /// such as a spawn zone's mob. It has a feature ID and a parent, remembers what it created, and
    /// removes exactly that when its parent unloads it.
    /// </summary>
    public abstract class LoadedFeature {
        /// <summary>Unique across the world, compared ignoring case. Typed, or generated with a <c>#</c>.</summary>
        public string featureId { get; private set; }
        /// <summary>The only thing that unloads it.</summary>
        public IFeatureParent parent { get; private set; }
        public bool isLoaded { get; private set; }

        internal void Attach(string featureId, IFeatureParent parent) {
            if (this.featureId != null) {
                throw new InvalidOperationException($"Feature '{this.featureId}' has already been added.");
            }
            this.featureId = featureId;
            this.parent = parent;
            isLoaded = true;
        }

        /// <summary>The entity this feature is, if it's one. Its entity may have been despawned since.</summary>
        public virtual bool TryGetEntity(out EntityID id) {
            id = EntityID.INVALID;
            return false;
        }

        /// <summary>
        /// Removes what this feature created, and the feature itself. Only its parent calls this,
        /// from <see cref="IFeatureParent.TryUnloadChild"/>.
        /// </summary>
        public void Unload(FeatureUnloadContext ctx) {
            if (!isLoaded) {
                throw new InvalidOperationException($"Feature '{featureId}' isn't loaded.");
            }
            OnUnload(ctx);
            ctx.RemoveFeature(this);
            isLoaded = false;
        }

        /// <summary>Removes exactly what this feature created, and nothing else.</summary>
        protected abstract void OnUnload(FeatureUnloadContext ctx);
    }
}

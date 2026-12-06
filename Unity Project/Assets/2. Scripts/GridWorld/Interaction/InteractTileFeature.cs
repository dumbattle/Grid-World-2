using UnityEngine;

namespace GridWorld {
    /// <summary>An interact tile: the tiles it added an interaction to, which it removes as it unloads.</summary>
    public class InteractTileFeature : LoadedFeature {
        /// <summary>In world tiles.</summary>
        public RectInt tiles { get; }

        public InteractTileFeature(RectInt tiles) {
            this.tiles = tiles;
        }

        protected override void OnUnload(FeatureUnloadContext ctx) {
            ctx.RemoveTileInteractions(tiles);
        }
    }
}

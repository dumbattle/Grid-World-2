using UnityEngine;

namespace GridWorld {
    /// <summary>A trigger or door: the tiles it added a cutscene to, which it removes as it unloads.</summary>
    public class TriggerFeature : LoadedFeature {
        /// <summary>In world tiles.</summary>
        public RectInt tiles { get; }

        public TriggerFeature(RectInt tiles) {
            this.tiles = tiles;
        }

        protected override void OnUnload(FeatureUnloadContext ctx) {
            ctx.RemoveTriggers(tiles);
        }
    }
}

using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Checks a baked door's destination, then adds a <see cref="DoorCutscene"/> to each of its tiles
    /// as a trigger. Every area is added before any feature, so the destination can be any area.
    /// </summary>
    public class DoorFeatureType : WorldFeatureType<DoorData> {
        protected override LoadedFeature Load(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, DoorData data) {
            var name = data.id.Length > 0 ? $"a door '{data.id}'" : "a door";
            var tiles = data.tiles;
            var feature = $"Area '{area.areaId}' has {name} at {tiles.position}";

            if (tiles.width < 1 || tiles.height < 1) {
                throw new InvalidOperationException($"{feature} with a size of {tiles.size}.");
            }
            var bounds = area.localBounds;
            if (tiles.xMin < bounds.xMin || tiles.yMin < bounds.yMin || tiles.xMax > bounds.xMax || tiles.yMax > bounds.yMax) {
                throw new InvalidOperationException($"{feature} that reaches outside the area's bounds {bounds}.");
            }
            if ((Direction4)data.arrivalFacing == null) {
                throw new InvalidOperationException($"{feature} with no arrival facing.");
            }
            if (!ctx.TryGetWorldTile(data.destinationArea, data.destinationTile, out _)) {
                throw new InvalidOperationException($"{feature} that leads to {data.destinationTile} in area '{data.destinationArea}', which isn't a tile of any area.");
            }

            var cutscene = new DoorCutscene(data.destinationArea, data.destinationTile, data.arrivalFacing);
            var worldTiles = new RectInt(area.ToWorldTile(tiles.position), tiles.size);
            if (!ctx.TryAddTriggers(worldTiles, cutscene, out var clash)) {
                var local = clash - area.offset;
                throw new InvalidOperationException($"{feature} that covers {local}, which already has a trigger or door. A tile can have only one.");
            }

            var loaded = new TriggerFeature(worldTiles);
            ctx.AddFeature(loaded, parent, data.typedId);
            return loaded;
        }
    }
}

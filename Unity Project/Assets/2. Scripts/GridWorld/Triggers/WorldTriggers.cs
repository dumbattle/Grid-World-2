using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Every trigger in the world: one cutscene per tile, which plays when the player finishes a step
    /// onto that tile.
    /// </summary>
    public class WorldTriggers {
        Dictionary<Vector2Int, ICutscene> tile2trigger = new Dictionary<Vector2Int, ICutscene>();

        public int tileCount => tile2trigger.Count;

        /// <summary>
        /// Adds the cutscene to every tile, or to none: if a tile already has a trigger, returns false
        /// with the first one found in <paramref name="clash"/>.
        /// </summary>
        public bool TryAddTiles(RectInt tiles, ICutscene cutscene, out Vector2Int clash) {
            for (int y = tiles.yMin; y < tiles.yMax; y++) {
                for (int x = tiles.xMin; x < tiles.xMax; x++) {
                    var tile = new Vector2Int(x, y);
                    if (tile2trigger.ContainsKey(tile)) {
                        clash = tile;
                        return false;
                    }
                }
            }

            for (int y = tiles.yMin; y < tiles.yMax; y++) {
                for (int x = tiles.xMin; x < tiles.xMax; x++) {
                    tile2trigger.Add(new Vector2Int(x, y), cutscene);
                }
            }
            clash = default;
            return true;
        }

        public void RemoveTiles(RectInt tiles) {
            for (int y = tiles.yMin; y < tiles.yMax; y++) {
                for (int x = tiles.xMin; x < tiles.xMax; x++) {
                    tile2trigger.Remove(new Vector2Int(x, y));
                }
            }
        }

        public bool TryGet(Vector2Int tile, out ICutscene cutscene) {
            return tile2trigger.TryGetValue(tile, out cutscene);
        }
    }
}

using LPE;
using UnityEngine;

namespace GridWorld {
    public static class TileFunctions {
        public static bool CanEnter<T>(this T ctx, Vector2Int tile, Direction4 direction)
                    where T : IWorldFunctionContext, IPerm_ReadTileAccess {
            return ctx.data.tiles.CanEnter(tile, direction);
        }

        public static bool CanEnterFromAnyDirection<T>(this T ctx, Vector2Int tile)
                    where T : IWorldFunctionContext, IPerm_ReadTileAccess {
            return ctx.CanEnter(tile, Direction4.up) || ctx.CanEnter(tile, Direction4.down)
                || ctx.CanEnter(tile, Direction4.left) || ctx.CanEnter(tile, Direction4.right);
        }

        /// <summary>The entity on a tile, or <see cref="EntityID.INVALID"/> if it's free.</summary>
        public static EntityID GetEntityAt<T>(this T ctx, Vector2Int tile)
                    where T : IWorldFunctionContext, IPerm_QueryEntities {
            return ctx.data.occupancy.Get(tile);
        }

        /// <summary>
        /// The nearest tile to <paramref name="tile"/> that holds no entity and can be entered from
        /// some direction, searching outward by steps up to <see cref="TeleportFunctions.SearchRange"/>
        /// in the same fixed order as a teleport. The tile itself counts if it's free.
        /// </summary>
        public static bool TryFindFreeTile<T>(this T ctx, Vector2Int tile, out Vector2Int found)
                    where T : IWorldFunctionContext, IPerm_ReadTileAccess, IPerm_QueryEntities {
            return FindFreeTile(ctx.data, EntityID.INVALID, tile, TeleportFunctions.SearchRange, out found);
        }

        // Nearest by steps, then in a fixed order, so the result is always the same. A tile holding
        // only `self` counts as free.
        internal static bool FindFreeTile(WorldInstance data, EntityID self, Vector2Int tile, int searchRange, out Vector2Int found) {
            if (IsFree(data, self, tile)) {
                found = tile;
                return true;
            }

            for (int range = 1; range <= searchRange; range++) {
                for (int dx = -range; dx <= range; dx++) {
                    int dy = range - Mathf.Abs(dx);
                    var below = new Vector2Int(tile.x + dx, tile.y - dy);
                    if (IsFree(data, self, below)) {
                        found = below;
                        return true;
                    }
                    var above = new Vector2Int(tile.x + dx, tile.y + dy);
                    if (dy != 0 && IsFree(data, self, above)) {
                        found = above;
                        return true;
                    }
                }
            }

            found = tile;
            return false;
        }

        static bool IsFree(WorldInstance data, EntityID self, Vector2Int tile) {
            var occupant = data.occupancy.Get(tile);
            if (occupant.IsValid() && occupant != self) {
                return false;
            }
            var tiles = data.tiles;
            return tiles.CanEnter(tile, Direction4.up) || tiles.CanEnter(tile, Direction4.down)
                || tiles.CanEnter(tile, Direction4.left) || tiles.CanEnter(tile, Direction4.right);
        }
    }
}

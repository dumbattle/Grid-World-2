using UnityEngine;

namespace GridWorld {
    public static class AreaFunctions {
        public static int GetAreaCount<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_QueryAreas {
            return ctx.data.areas.count;
        }

        public static string GetAreaId<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_QueryAreas {
            return ctx.data.areas.GetId(index);
        }

        public static RectInt GetAreaBounds<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_ReadAreas {
            return ctx.data.areas.GetBounds(index);
        }

        public static bool IsAreaActive<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_ReadAreas {
            return ctx.data.areas.IsActive(index);
        }

        /// <summary>
        /// Whether the area's features are loaded. It follows the active flag: an area loads in the
        /// spawn phase after it activates, and unloads in the despawn phase after it deactivates.
        /// </summary>
        public static bool IsAreaLoaded<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_ReadAreas {
            return ctx.data.areas.IsLoaded(index);
        }

        /// <summary>Call once the area's features have loaded.</summary>
        public static void MarkAreaLoaded<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_MarkAreasLoaded {
            ctx.data.areas.SetLoaded(index, true);
        }

        /// <summary>Call once the area's features have unloaded.</summary>
        public static void MarkAreaUnloaded<T>(this T ctx, int index)
                    where T : IWorldFunctionContext, IPerm_MarkAreasUnloaded {
            ctx.data.areas.SetLoaded(index, false);
        }

        /// <summary>Whether the area holding <paramref name="tile"/> is active. False outside every area.</summary>
        public static bool IsInActiveArea<T>(this T ctx, Vector2Int tile)
                    where T : IWorldFunctionContext, IPerm_ReadAreas {
            int index = ctx.data.areas.IndexOf(tile);
            return index >= 0 && ctx.data.areas.IsActive(index);
        }

        /// <summary>
        /// The world tile for a tile local to the area with this ID. Returns false if there's no such
        /// area, or the tile is outside it. Doors and saves store area tiles like this, because
        /// interior offsets can change between bakes.
        /// </summary>
        public static bool TryGetWorldTile<T>(this T ctx, string areaId, Vector2Int localTile, out Vector2Int worldTile)
                    where T : IWorldFunctionContext, IPerm_ReadAreas {
            var areas = ctx.data.areas;
            int index = areas.IndexOf(areaId);
            if (index < 0) {
                worldTile = localTile;
                return false;
            }
            worldTile = localTile + areas.GetOffset(index);
            return areas.GetBounds(index).Contains(worldTile);
        }

        public static void SetAreaActive<T>(this T ctx, int index, bool active)
                    where T : IWorldFunctionContext, IPerm_UpdateAreas {
            ctx.data.areas.SetActive(index, active);
        }
    }
}

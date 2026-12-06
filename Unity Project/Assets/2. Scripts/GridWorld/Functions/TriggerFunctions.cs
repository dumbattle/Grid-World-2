using System;
using UnityEngine;

namespace GridWorld {
    public static class TriggerFunctions {
        /// <summary>
        /// Adds the cutscene to every tile in <paramref name="worldTiles"/>, or to none: if one
        /// already has a trigger, returns false with it in <paramref name="clash"/>.
        /// </summary>
        public static bool TryAddTriggers<T>(this T ctx, RectInt worldTiles, ICutscene cutscene, out Vector2Int clash)
                    where T : IWorldFunctionContext, IPerm_LoadFeatures {
            if (cutscene == null) {
                throw new ArgumentNullException(nameof(cutscene));
            }
            if (worldTiles.width < 1 || worldTiles.height < 1) {
                throw new ArgumentException($"Triggers need at least one tile, not {worldTiles.size}.", nameof(worldTiles));
            }
            return ctx.data.triggers.TryAddTiles(worldTiles, cutscene, out clash);
        }

        /// <summary>Removes the trigger from every tile in <paramref name="worldTiles"/>. Only the feature that added them calls this, as it unloads.</summary>
        public static void RemoveTriggers<T>(this T ctx, RectInt worldTiles)
                    where T : IWorldFunctionContext, IPerm_UnloadFeatures {
            ctx.data.triggers.RemoveTiles(worldTiles);
        }

        public static bool TryGetTriggerAt<T>(this T ctx, Vector2Int tile, out ICutscene cutscene)
                    where T : IWorldFunctionContext, IPerm_ReadTriggers {
            return ctx.data.triggers.TryGet(tile, out cutscene);
        }
    }
}

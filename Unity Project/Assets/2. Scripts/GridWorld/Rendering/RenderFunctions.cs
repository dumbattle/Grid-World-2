using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    public static class RenderFunctions {
        /// <summary>Fills the list with every entity.</summary>
        public static void CollectEntities<T>(this T ctx, List<EntityID> entities)
                    where T : IWorldFunctionContext, IPerm_QueryEntities {
            foreach (var pair in ctx.data.components.tile) {
                entities.Add(pair.Key);
            }
        }

        /// <summary>
        /// Whether either end of the entity's current step is in an active area. For an idle entity,
        /// that's its own tile. Checking both ends keeps a sprite visible for the whole of a step
        /// across the edge of an active area. False once the entity has been despawned.
        /// </summary>
        public static bool IsEntityInActiveArea<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_Rendering {
            var components = ctx.data.components;
            var areas = ctx.data.areas;
            if (components.step.TryGet(id, out var step)) {
                return IsActiveTile(areas, step.from) || IsActiveTile(areas, step.to);
            }
            return components.tile.TryGet(id, out var tile) && IsActiveTile(areas, tile);
        }

        static bool IsActiveTile(WorldAreas areas, Vector2Int tile) {
            int index = areas.IndexOf(tile);
            return index >= 0 && areas.IsActive(index);
        }

        /// <summary>
        /// The entity's current step, or an idle step on its tile if it has none. False once the
        /// entity has been despawned.
        /// </summary>
        public static bool TryGetStep<T>(this T ctx, EntityID id, out Step step)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            var components = ctx.data.components;
            if (components.step.TryGet(id, out step)) {
                return true;
            }
            if (components.tile.TryGet(id, out var tile)) {
                step = Step.Idle(tile);
                return true;
            }
            return false;
        }

        /// <summary>
        /// The entity's position in tiles, blended between the last two ticks. The tile's lower-left
        /// corner is at its coordinate, so add half a tile for its centre. False once the entity has
        /// been despawned.
        /// </summary>
        public static bool TryGetBlendedPosition<T>(this T ctx, EntityID id, float alpha, out Vector2 position)
                    where T : IWorldFunctionContext, IPerm_Rendering {
            var components = ctx.data.components;
            if (components.step.TryGet(id, out var step)) {
                position = step.BlendedPosition(alpha);
                return true;
            }
            if (components.tile.TryGet(id, out var tile)) {
                position = tile;
                return true;
            }
            position = default;
            return false;
        }
    }
}

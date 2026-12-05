using LPE;
using UnityEngine;

namespace GridWorld {
    public static class EntityFunctions {
        public static EntityID GetPlayer<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_QueryEntities {
            return ctx.data.player;
        }

        /// <summary>False once the entity has been despawned.</summary>
        public static bool EntityExists<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.entityIds.Exists(id);
        }

        /// <summary>False once the entity has been despawned.</summary>
        public static bool TryGetTile<T>(this T ctx, EntityID id, out Vector2Int tile)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.tile.TryGet(id, out tile);
        }

        /// <summary>False once the entity has been despawned.</summary>
        public static bool TryGetFacing<T>(this T ctx, EntityID id, out Direction4 facing)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.facing.TryGet(id, out facing);
        }

        public static bool HasStep<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.step.Has(id);
        }

        /// <summary>False once the entity has been despawned, or if it has no step component.</summary>
        public static bool TryGetStepState<T>(this T ctx, EntityID id, out StepState state)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            if (ctx.data.components.step.TryGet(id, out var step)) {
                state = step.state;
                return true;
            }
            state = StepState.Idle;
            return false;
        }

        /// <summary>True while a cutscene holds the entity. Decision systems leave it alone.</summary>
        public static bool IsLocked<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_ReadEntities {
            return ctx.data.components.scripted.Has(id);
        }

        /// <summary>
        /// The entity that is the loaded feature with this ID, compared ignoring case, such as a
        /// baked NPC. False once it's despawned or unloaded.
        /// </summary>
        public static bool TryGetEntity<T>(this T ctx, string featureId, out EntityID id)
                    where T : IWorldFunctionContext, IPerm_QueryEntities {
            var data = ctx.data;
            if (!string.IsNullOrEmpty(featureId)
                    && data.featureId2feature.TryGetValue(featureId, out var feature)
                    && feature.TryGetEntity(out id)
                    && data.entityIds.Exists(id)) {
                return true;
            }
            id = EntityID.INVALID;
            return false;
        }    }
}

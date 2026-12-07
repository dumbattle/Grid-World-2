using LPE;
using UnityEngine;

namespace GridWorld {
    public static class TeleportFunctions {
        // How far a teleport looks for a free tile when its destination is taken, in tiles.
        public const int SearchRange = 8;

        /// <summary>
        /// Moves the entity to <paramref name="tile"/> at once, ignoring anything in the way, and
        /// leaves it idle there. Any move request it made this tick is dropped. If the tile holds
        /// another entity or can't be entered, it lands on the nearest free tile instead, within
        /// <see cref="SearchRange"/>. Returns false and leaves the entity where it is if there's none.
        /// A <paramref name="facing"/> also turns it once it lands.
        /// </summary>
        public static bool Teleport<T>(this T ctx, EntityID id, Vector2Int tile, out Vector2Int landed, Direction4 facing = null)
                    where T : IWorldFunctionContext, IPerm_Teleport {
            var data = ctx.data;
            if (!TileFunctions.FindFreeTile(data, id, tile, SearchRange, out landed)) {
                return false;
            }

            var components = data.components;
            var from = components.tile.Get(id);
            data.occupancy.Release(from, id);
            data.occupancy.Claim(landed, id);
            components.tile.Set(id, landed);
            components.step.Set(id, Step.Idle(landed));
            if (facing != null) {
                components.facing.Set(id, facing);
            }
            data.id2moveRequest.Remove(id);
            return true;
        }
    }
}

using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    public static class SetupFunctions {
        /// <summary><paramref name="offset"/> is the area's world offset, so local tiles can be converted later.</summary>
        public static void AddArea<T>(this T ctx, string areaId, AreaTiles area, Vector2Int offset = default)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            if (area == null) {
                throw new ArgumentNullException(nameof(area));
            }
            ctx.data.areas.Add(areaId, area.bounds, offset);
            ctx.data.tiles.AddArea(area);
        }

        /// <summary>
        /// Makes the entity the player. Only the player spawn calls this, as it loads. A world has
        /// one player, who never unloads, so it throws if there already is one.
        /// </summary>
        public static void SetPlayer<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_LoadFeatures {
            var data = ctx.data;
            if (data.entityIds.Exists(data.player)) {
                throw new InvalidOperationException($"The world already has a player, {data.player}.");
            }
            data.player = id;
        }

        /// <summary>Starts ticking the zone. Add it as a feature first, since its mobs' IDs start with its own.</summary>
        public static void AddSpawnZone<T>(this T ctx, SpawnZone zone)
                    where T : IWorldFunctionContext, IPerm_LoadFeatures {
            if (zone == null) {
                throw new ArgumentNullException(nameof(zone));
            }
            if (!zone.isLoaded) {
                throw new InvalidOperationException("Add a spawn zone as a feature before adding it to the world.");
            }
            ctx.data.spawnZones.Add(zone);
        }

        /// <summary>Stops ticking the zone. Only the zone calls this, as it unloads.</summary>
        public static void RemoveSpawnZone<T>(this T ctx, SpawnZone zone)
                    where T : IWorldFunctionContext, IPerm_UnloadFeatures {
            ctx.data.spawnZones.Remove(zone);
        }

        public static void SeedRandom<T>(this T ctx, int seed)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            ctx.data.random = new System.Random(seed);
        }

        public static void SetViewSize<T>(this T ctx, Vector2Int viewTiles)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            if (viewTiles.x <= 0 || viewTiles.y <= 0) {
                throw new ArgumentOutOfRangeException(nameof(viewTiles), $"The view needs a positive size, not {viewTiles}.");
            }
            ctx.data.viewTiles = viewTiles;
        }
    }
}

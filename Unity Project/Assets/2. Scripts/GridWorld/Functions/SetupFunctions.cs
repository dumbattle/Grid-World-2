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

        public static void SetPlayer<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            ctx.data.player = id;
        }

        public static void AddSpawnZone<T>(this T ctx, SpawnZone zone)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            if (zone == null) {
                throw new ArgumentNullException(nameof(zone));
            }
            ctx.data.spawnZones.Add(zone);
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

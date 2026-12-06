using System;
using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// Builds world state from baked data: every area's tiles first, then every feature record, so
    /// features can rely on all tile data being in place.
    /// </summary>
    public static class WorldStartup {
        public static void Load(WorldSetupContext setup, FeatureLoadContext load, WorldDataSO world, WorldFeatureCatalogue catalogue) {
            if (world == null) {
                throw new ArgumentNullException(nameof(world));
            }
            Load(setup, load, world.areas, catalogue);
        }

        public static void Load(WorldSetupContext setup, FeatureLoadContext load, IReadOnlyList<AreaDataSO> areas, WorldFeatureCatalogue catalogue) {
            AddAreas(setup, areas);
            LoadAllAreas(load, areas, catalogue);
        }

        /// <summary>
        /// Checks the areas, then adds every area's tiles and the parent of its records. Throws
        /// before adding anything if the areas overlap or share an ID.
        /// </summary>
        public static void AddAreas(WorldSetupContext setup, IReadOnlyList<AreaDataSO> areas) {
            var error = WorldValidation.FindError(areas);
            if (error != null) {
                throw new InvalidOperationException(error);
            }

            for (int i = 0; i < areas.Count; i++) {
                setup.AddArea(areas[i].areaId, areas[i].CreateTiles(), areas[i].offset);
                setup.AddLoadedArea(areas[i].areaId);
            }
        }

        /// <summary>Loads every area's records, after <see cref="AddAreas"/>.</summary>
        public static void LoadAllAreas(FeatureLoadContext load, IReadOnlyList<AreaDataSO> areas, WorldFeatureCatalogue catalogue) {
            for (int i = 0; i < areas.Count; i++) {
                var area = areas[i];
                if (!load.TryGetLoadedArea(area.areaId, out var parent)) {
                    throw new InvalidOperationException($"Area '{area.areaId}' hasn't been added.");
                }
                parent.LoadAll(load, area, catalogue);
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// Builds world state from baked data: every area's tiles and the parent of its records, then
    /// the features that load with the world, such as the player. Every other feature loads with
    /// its area, once the area activates.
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
            LoadGlobalFeatures(load, areas, catalogue);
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
                setup.AddLoadedArea(areas[i].areaId, areas[i]);
            }
        }

        /// <summary>
        /// Loads the records of <paramref name="areas"/> whose type loads with the world, such as the
        /// player spawn, after <see cref="AddAreas"/>. Throws on bad data, naming the area. Records
        /// with a missing class or an unknown type are skipped here, and reported when their area loads.
        /// One with a load condition is an error, because these load once and never check it again.
        /// </summary>
        public static void LoadGlobalFeatures(FeatureLoadContext load, IReadOnlyList<AreaDataSO> areas, WorldFeatureCatalogue catalogue) {
            for (int i = 0; i < areas.Count; i++) {
                var area = areas[i];
                if (!load.TryGetLoadedArea(area.areaId, out var parent)) {
                    throw new InvalidOperationException($"Area '{area.areaId}' hasn't been added.");
                }

                var records = area.featureRecords;
                for (int r = 0; r < records.Count; r++) {
                    var record = records[r];
                    if (record == null || !catalogue.TryGet(record.GetType(), out var loader) || !loader.loadsWithWorld) {
                        continue;
                    }
                    if (record is IdentifiedFeatureData identified && identified.loadWhen != null) {
                        var name = identified.id.Length > 0 ? $"'{identified.id}'" : record.GetType().Name;
                        throw new InvalidOperationException($"Area '{area.areaId}': {name} loads with the world, so it can't have a load condition.");
                    }
                    loader.LoadRecord(load, parent, area, record);
                }
            }
        }
    }
}

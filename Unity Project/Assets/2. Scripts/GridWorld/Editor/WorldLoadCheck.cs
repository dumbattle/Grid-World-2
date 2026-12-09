using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Loads an area's baked records into a scratch world, unloads the area, and reports every error
    /// a feature type's Load threw, then anything the unload left behind besides the player. Records
    /// that load with the world, such as the player spawn, load first, as at startup. Load conditions
    /// are checked for errors but ignored, so features that load only later in the game are checked
    /// too. The bake runs it for the area just baked, and a menu command runs it over every world
    /// and checks every progress key's ID.
    /// </summary>
    public static class WorldLoadCheck {
        /// <summary>Checks every area in turn, each in its own scratch world. Empty if nothing is wrong.</summary>
        public static List<string> CheckWorld(IReadOnlyList<AreaDataSO> areas, WorldFeatureCatalogue catalogue) {
            var worldError = WorldValidation.FindError(areas);
            if (worldError != null) {
                return new List<string> { worldError };
            }

            var errors = new List<string>();
            for (int i = 0; i < areas.Count; i++) {
                errors.AddRange(CheckArea(areas, areas[i].areaId, catalogue));
            }
            return errors;
        }

        /// <summary>
        /// Checks one area. Every area's tiles are added first, so records that refer to other areas,
        /// such as doors, can be checked. Empty if nothing is wrong.
        /// </summary>
        public static List<string> CheckArea(IReadOnlyList<AreaDataSO> areas, string areaId, WorldFeatureCatalogue catalogue) {
            var errors = new List<string>();
            var worldError = WorldValidation.FindError(areas);
            if (worldError != null) {
                errors.Add(worldError);
                return errors;
            }

            AreaDataSO area = null;
            for (int i = 0; i < areas.Count; i++) {
                if (string.Equals(areas[i].areaId, areaId, StringComparison.OrdinalIgnoreCase)) {
                    area = areas[i];
                }
            }
            if (area == null) {
                errors.Add($"Area '{areaId}' isn't in the world.");
                return errors;
            }

            var world = new WorldInstance();
            WorldStartup.AddAreas(world.GetContext<WorldSetupContext>(), areas);

            // As startup does: this area's records that load with the world, such as the player
            // spawn, load first, under the global parent.
            var load = world.GetContext<FeatureLoadContext>();
            try {
                WorldStartup.LoadGlobalFeatures(load, new[] { area }, catalogue);
            }
            catch (Exception e) {
                errors.Add($"Area '{area.areaId}': {e.Message}");
                return errors;
            }

            load.TryGetLoadedArea(area.areaId, out var loadedArea);
            var records = area.featureRecords;
            for (int i = 0; i < records.Count; i++) {
                try {
                    loadedArea.LoadRecord(load, i, catalogue, ignoreConditions: true);
                }
                catch (Exception e) {
                    errors.Add($"Area '{area.areaId}', record {i}{Describe(records[i])}: {e.Message}");
                }
            }

            // A record that threw may have left part of its state behind, which would show up as
            // leftovers, so those are only looked for once everything loads.
            if (errors.Count > 0) {
                return errors;
            }

            try {
                loadedArea.UnloadAll(world.GetContext<FeatureUnloadContext>());
            }
            catch (Exception e) {
                errors.Add($"Area '{area.areaId}' threw while unloading: {e.Message}");
                return errors;
            }

            FindLeftovers(world, area.areaId, errors);
            return errors;
        }

        static void FindLeftovers(WorldInstance world, string areaId, List<string> errors) {
            var prefix = $"Area '{areaId}' left something behind after it unloaded:";
            bool hasPlayer = world.entityIds.Exists(world.player);

            foreach (var feature in world.featureId2feature.Values) {
                if (hasPlayer && feature.TryGetEntity(out var id) && id == world.player) {
                    continue;
                }
                errors.Add($"{prefix} feature '{feature.featureId}' ({feature.GetType().Name}) is still loaded.");
            }

            int entities = world.entityIds.liveCount - (hasPlayer ? 1 : 0);
            if (entities > 0) {
                errors.Add($"{prefix} {entities} entities besides the player still exist.");
            }
            if (world.triggers.tileCount > 0) {
                errors.Add($"{prefix} {world.triggers.tileCount} tiles still have a trigger.");
            }
            if (world.interactions.tileCount > 0) {
                errors.Add($"{prefix} {world.interactions.tileCount} tiles still have an interaction.");
            }
            if (world.spawnZones.Count > 0) {
                errors.Add($"{prefix} {world.spawnZones.Count} spawn zones are still ticking.");
            }
        }

        static string Describe(WorldFeatureData record) {
            if (record == null) {
                return "";
            }
            var name = record is IdentifiedFeatureData identified && identified.id.Length > 0 ? $" '{identified.id}'" : "";
            return $" ({record.GetType().Name}{name})";
        }

        [MenuItem("Grid World/Check World Loading")]
        internal static void CheckAllWorlds() {
            int worlds = 0;
            int problems = 0;

            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(WorldDataSO)}")) {
                var world = AssetDatabase.LoadAssetAtPath<WorldDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                worlds++;
                foreach (var error in CheckWorld(world.areas, world.BuildFeatureCatalogue())) {
                    Debug.LogError($"World data '{world.name}': {error}", world);
                    problems++;
                }
            }

            var keys = ProgressKeyChecks.FindAllInProject();
            foreach (var error in ProgressKeyChecks.FindProblems(keys)) {
                Debug.LogError($"Grid World: {error}");
                problems++;
            }

            if (problems == 0) {
                Debug.Log($"Grid World: checked loading in {worlds} world data assets and {keys.Count} progress keys. Every area loads and unloads cleanly.");
            }
        }
    }
}

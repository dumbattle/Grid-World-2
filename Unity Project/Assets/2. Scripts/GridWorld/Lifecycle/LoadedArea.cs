using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// The parent of the features loaded from one area's records. It keeps one slot per record,
    /// holding the record's feature while it's loaded. Unloading a child empties its slot, and
    /// unloading the area skips slots already empty. Records whose type loads with the world, such
    /// as the player spawn, are never loaded here, and a record whose load condition doesn't hold
    /// leaves its slot empty until the area loads again.
    /// </summary>
    public class LoadedArea : IFeatureParent {
        LoadedFeature[] slots = Array.Empty<LoadedFeature>();

        public string areaId { get; }
        /// <summary>The baked records it loads from. Null for an area with no data, which loads nothing.</summary>
        public AreaDataSO data { get; }
        public string generatedIdPrefix => areaId;

        public LoadedArea(string areaId, AreaDataSO data = null) {
            if (data != null && !string.Equals(data.areaId, areaId, StringComparison.OrdinalIgnoreCase)) {
                throw new ArgumentException($"Area '{areaId}' can't load the records of area '{data.areaId}'.", nameof(data));
            }
            this.areaId = areaId;
            this.data = data;
        }

        /// <summary>The feature loaded from record <paramref name="index"/>, if it's loaded.</summary>
        public bool TryGetSlot(int index, out LoadedFeature feature) {
            feature = index >= 0 && index < slots.Length ? slots[index] : null;
            return feature != null;
        }

        /// <summary>
        /// Loads every record, in bake order, and returns how many loaded. A record that throws is
        /// logged as an error naming the area, and its slot stays empty, so one bad record doesn't
        /// stop the rest. The load check finds these before play.
        /// </summary>
        public int LoadAll(FeatureLoadContext ctx, WorldFeatureCatalogue catalogue) {
            if (data == null) {
                return 0;
            }

            int loaded = 0;
            var count = data.featureRecords.Count;
            for (int i = 0; i < count; i++) {
                try {
                    if (LoadRecord(ctx, i, catalogue)) {
                        loaded++;
                    }
                }
                catch (Exception e) {
                    Debug.LogError($"Grid World: area '{areaId}' couldn't load record {i}: {e.Message}");
                }
            }
            return loaded;
        }

        /// <summary>
        /// Loads one record through its feature type, and keeps the feature in the record's slot.
        /// Returns false without loading anything if the record's type loads with the world instead,
        /// or if its load condition doesn't hold, unless <paramref name="ignoreConditions"/> is set,
        /// as the load check does. Throws on bad data, including a bad load condition, naming the area.
        /// </summary>
        public bool LoadRecord(FeatureLoadContext ctx, int index, WorldFeatureCatalogue catalogue, bool ignoreConditions = false) {
            if (data == null) {
                throw new InvalidOperationException($"Area '{areaId}' has no data to load records from.");
            }

            var records = data.featureRecords;
            if (slots.Length != records.Count) {
                if (Array.FindIndex(slots, slot => slot != null) >= 0) {
                    throw new InvalidOperationException($"Area '{areaId}' has features loaded from a different set of records.");
                }
                slots = new LoadedFeature[records.Count];
            }
            if (slots[index] != null) {
                throw new InvalidOperationException($"Area '{areaId}' has already loaded record {index}.");
            }

            var record = records[index];
            if (record == null) {
                // A record's class was renamed, moved, or deleted after it was baked.
                throw new InvalidOperationException($"Area '{areaId}' has a feature record whose class is missing. Rebake the area.");
            }

            var loader = catalogue.Get(record.GetType(), areaId);
            if (loader.loadsWithWorld) {
                return false;
            }
            if (record is IdentifiedFeatureData identified && identified.loadWhen != null) {
                string error = identified.loadWhen.FindError();
                if (error != null) {
                    var name = identified.id.Length > 0 ? $"'{identified.id}'" : $"record {index}";
                    throw new InvalidOperationException($"Area '{areaId}': {name} has a bad load condition. {error}");
                }
                if (!ignoreConditions && !identified.loadWhen.Holds(ctx)) {
                    return false;
                }
            }
            slots[index] = loader.LoadRecord(ctx, this, data, record);
            return true;
        }

        /// <summary>Unloads every loaded record's feature, and everything under it. Returns how many unloaded.</summary>
        public int UnloadAll(FeatureUnloadContext ctx) {
            int unloaded = 0;
            for (int i = 0; i < slots.Length; i++) {
                var feature = slots[i];
                slots[i] = null;
                if (feature != null && feature.isLoaded && feature.parent == this) {
                    feature.Unload(ctx);
                    unloaded++;
                }
            }
            return unloaded;
        }

        public bool TryUnloadChild(FeatureUnloadContext ctx, LoadedFeature child) {
            if (child.parent != this) {
                return false;
            }
            int index = Array.IndexOf(slots, child);
            if (index >= 0) {
                slots[index] = null;
            }
            child.Unload(ctx);
            return true;
        }
    }
}

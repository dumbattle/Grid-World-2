using System;

namespace GridWorld {
    /// <summary>
    /// The parent of the features loaded from one area's records. It keeps one slot per record,
    /// holding the record's feature while it's loaded. Unloading a child empties its slot, and
    /// unloading the area skips slots already empty.
    /// </summary>
    public class LoadedArea : IFeatureParent {
        LoadedFeature[] slots = Array.Empty<LoadedFeature>();

        public string areaId { get; }
        public string generatedIdPrefix => areaId;

        public LoadedArea(string areaId) {
            this.areaId = areaId;
        }

        /// <summary>The feature loaded from record <paramref name="index"/>, if it's loaded.</summary>
        public bool TryGetSlot(int index, out LoadedFeature feature) {
            feature = index >= 0 && index < slots.Length ? slots[index] : null;
            return feature != null;
        }

        /// <summary>Loads every record of <paramref name="area"/>, in bake order.</summary>
        public void LoadAll(FeatureLoadContext ctx, AreaDataSO area, WorldFeatureCatalogue catalogue) {
            var count = area.featureRecords.Count;
            for (int i = 0; i < count; i++) {
                LoadRecord(ctx, area, i, catalogue);
            }
        }

        /// <summary>
        /// Loads one record through its feature type, and keeps the feature in the record's slot.
        /// Throws on bad data, naming the area.
        /// </summary>
        public void LoadRecord(FeatureLoadContext ctx, AreaDataSO area, int index, WorldFeatureCatalogue catalogue) {
            if (!string.Equals(area.areaId, areaId, StringComparison.OrdinalIgnoreCase)) {
                throw new ArgumentException($"Area '{areaId}' can't load the records of area '{area.areaId}'.", nameof(area));
            }

            var records = area.featureRecords;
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
            slots[index] = catalogue.Get(record.GetType(), areaId).LoadRecord(ctx, this, area, record);
        }

        /// <summary>
        /// Unloads every loaded record's feature, and everything under it. A record whose feature
        /// belongs to another parent, such as the player's, is only forgotten.
        /// </summary>
        public void UnloadAll(FeatureUnloadContext ctx) {
            for (int i = 0; i < slots.Length; i++) {
                var feature = slots[i];
                slots[i] = null;
                if (feature != null && feature.isLoaded && feature.parent == this) {
                    feature.Unload(ctx);
                }
            }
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

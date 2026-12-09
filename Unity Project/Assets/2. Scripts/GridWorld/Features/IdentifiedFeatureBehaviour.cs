using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// A feature with an ID that's unique across the world. Saves, cutscenes, and feature edits find
    /// the feature by it. The bake copies the ID and the load condition onto the record that
    /// <see cref="BakeRecord"/> returns.
    /// </summary>
    public abstract class IdentifiedFeatureBehaviour : WorldFeatureBehaviour {
        [Tooltip("Unique across the world, ignoring case. Letters, digits, '_' and '-'.")]
        [SerializeField] string id;
        [Tooltip("Optional. While it doesn't hold, the feature doesn't load with its area. Checked each time the area loads.")]
        [SerializeReference, ProgressConditionPicker] ProgressCondition loadWhen;

        /// <summary>Empty if no ID is set.</summary>
        public string featureId => id ?? "";
        /// <summary>Null if the feature always loads.</summary>
        public ProgressCondition loadCondition => loadWhen;

        public sealed override void Bake(WorldFeatureBaker baker) {
            var record = BakeRecord(baker);
            if (record == null) {
                return;
            }
            record.SetId(featureId);
            record.SetLoadWhen(ProgressConditionCopy.Of(loadWhen));
            baker.Add(record);
        }

        /// <summary>Returns the feature's record, or null after logging an error with the baker.</summary>
        protected abstract IdentifiedFeatureData BakeRecord(WorldFeatureBaker baker);
    }
}

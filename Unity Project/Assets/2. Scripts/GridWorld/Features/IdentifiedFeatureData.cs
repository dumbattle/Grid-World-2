using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>The baked record of an <see cref="IdentifiedFeatureBehaviour"/>.</summary>
    [Serializable]
    public abstract class IdentifiedFeatureData : WorldFeatureData {
        [SerializeField] string featureId;
        [SerializeReference] ProgressCondition loadCondition;

        /// <summary>Empty for a feature baked without an ID.</summary>
        public string id => featureId ?? "";
        /// <summary>The typed ID, or null for a feature baked without one, so loading generates one.</summary>
        public string typedId => string.IsNullOrEmpty(featureId) ? null : featureId;
        /// <summary>While it doesn't hold, the record doesn't load with its area. Null if it always loads.</summary>
        public ProgressCondition loadWhen => loadCondition;

        internal void SetId(string id) {
            featureId = id;
        }

        internal void SetLoadWhen(ProgressCondition condition) {
            loadCondition = condition;
        }
    }
}

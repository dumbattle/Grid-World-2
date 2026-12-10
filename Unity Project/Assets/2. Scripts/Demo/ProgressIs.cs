using System;
using GridWorld;
using UnityEngine;

namespace Demo {
    /// <summary>
    /// Holds when a key's value is exactly <c>n</c>. For keys whose value is read as a choice, such
    /// as the wood type, where 1, 2, and 3 each mean a different pick.
    /// </summary>
    [Serializable]
    public sealed class ProgressIs : ProgressCondition {
        [SerializeField] ProgressKeySO key;
        [Tooltip("Holds when the key's value is exactly this. 0 means never set.")]
        [SerializeField] int n;

        public ProgressIs() { }

        public ProgressIs(ProgressKeySO key, int n) {
            this.key = key;
            this.n = n;
        }

        public override bool Holds<T>(T ctx) {
            return ctx.GetProgress(key) == n;
        }

        public override string FindError() {
            if (key == null) {
                return "An Is condition has no progress key.";
            }
            string error = FeatureIds.FindFormatError(key.keyId);
            if (error != null) {
                return $"Progress key '{key.name}' has a bad ID. {error}";
            }
            if (n < 0) {
                return $"An Is condition on '{key.keyId}' needs a value of 0 or more, not {n}.";
            }
            return null;
        }
    }
}

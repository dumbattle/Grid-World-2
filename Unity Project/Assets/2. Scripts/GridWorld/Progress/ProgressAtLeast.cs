using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>Holds when a key's value is at least <c>n</c>. With the default of 1, that's a flag being set.</summary>
    [Serializable]
    public sealed class ProgressAtLeast : ProgressCondition {
        [SerializeField] ProgressKeySO key;
        [Tooltip("Holds when the key's value is at least this. 1 means the flag is set.")]
        [SerializeField] int n = 1;

        public ProgressKeySO progressKey => key;
        public int value => n;

        public ProgressAtLeast() { }

        public ProgressAtLeast(ProgressKeySO key, int n = 1) {
            this.key = key;
            this.n = n;
        }

        public override bool Holds<T>(T ctx) {
            return ctx.GetProgress(key) >= n;
        }

        public override string FindError() {
            if (key == null) {
                return "An At Least condition has no progress key.";
            }
            string error = FeatureIds.FindFormatError(key.keyId);
            if (error != null) {
                return $"Progress key '{key.name}' has a bad ID. {error}";
            }
            if (n < 0) {
                return $"An At Least condition on '{key.keyId}' needs a value of 0 or more, not {n}.";
            }
            return null;
        }
    }
}

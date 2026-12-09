using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>Holds when its condition doesn't.</summary>
    [Serializable]
    public sealed class ProgressNot : ProgressCondition {
        [SerializeReference, ProgressConditionPicker] ProgressCondition condition;

        public ProgressNot() { }

        public ProgressNot(ProgressCondition condition) {
            this.condition = condition;
        }

        public override bool Holds<T>(T ctx) {
            return !condition.Holds(ctx);
        }

        public override string FindError() {
            return FindChildError(condition);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>Holds when at least one of its conditions does. An empty list is an error.</summary>
    [Serializable]
    public sealed class ProgressAny : ProgressCondition {
        [SerializeReference, ProgressConditionPicker] List<ProgressCondition> conditions = new List<ProgressCondition>();

        public ProgressAny() { }

        public ProgressAny(params ProgressCondition[] conditions) {
            this.conditions = new List<ProgressCondition>(conditions);
        }

        public override bool Holds<T>(T ctx) {
            foreach (var condition in conditions) {
                if (condition.Holds(ctx)) {
                    return true;
                }
            }
            return false;
        }

        public override string FindError() {
            return FindListError(conditions, "Any");
        }
    }
}

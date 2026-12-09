using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>Holds when every one of its conditions does. An empty list is an error.</summary>
    [Serializable]
    public sealed class ProgressAll : ProgressCondition {
        [SerializeReference, ProgressConditionPicker] List<ProgressCondition> conditions = new List<ProgressCondition>();

        public ProgressAll() { }

        public ProgressAll(params ProgressCondition[] conditions) {
            this.conditions = new List<ProgressCondition>(conditions);
        }

        public override bool Holds<T>(T ctx) {
            foreach (var condition in conditions) {
                if (!condition.Holds(ctx)) {
                    return false;
                }
            }
            return true;
        }

        public override string FindError() {
            return FindListError(conditions, "All");
        }
    }
}

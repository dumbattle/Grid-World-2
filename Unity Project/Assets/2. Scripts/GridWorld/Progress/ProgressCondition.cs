using System;
using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// A yes or no question about progress, such as a feature's load condition. Stored with
    /// <c>[SerializeReference]</c>, so conditions nest: <see cref="ProgressAtLeast"/> reads one key,
    /// and <see cref="ProgressNot"/>, <see cref="ProgressAll"/>, and <see cref="ProgressAny"/> combine others.
    /// </summary>
    [Serializable]
    public abstract class ProgressCondition {
        /// <summary>Whether the condition holds now. Throws on a condition that <see cref="FindError"/> rejects.</summary>
        public abstract bool Holds<T>(T ctx) where T : IWorldFunctionContext, IPerm_ReadProgress;

        /// <summary>What's wrong with the condition or anything inside it, or null if nothing is.</summary>
        public abstract string FindError();

        /// <summary>The child's error, or one for a missing child.</summary>
        protected static string FindChildError(ProgressCondition child) {
            return child == null ? "A condition is empty." : child.FindError();
        }

        /// <summary>The first child's error, or one for an empty list.</summary>
        protected static string FindListError(List<ProgressCondition> children, string kind) {
            if (children == null || children.Count == 0) {
                return $"An {kind} condition has no conditions in it.";
            }
            foreach (var child in children) {
                string error = FindChildError(child);
                if (error != null) {
                    return error;
                }
            }
            return null;
        }
    }
}

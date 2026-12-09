using System;
using UnityEditor;

namespace GridWorld {
    /// <summary>A dropdown of progress condition classes, then the chosen condition's own fields.</summary>
    [CustomPropertyDrawer(typeof(ProgressConditionPickerAttribute))]
    public class ProgressConditionPickerDrawer : SerializeReferencePickerDrawer {
        protected override Type baseType => typeof(ProgressCondition);
    }
}

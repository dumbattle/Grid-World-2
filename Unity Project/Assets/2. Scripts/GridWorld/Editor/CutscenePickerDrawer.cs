using System;
using UnityEditor;

namespace GridWorld {
    /// <summary>A dropdown of cutscene classes, then the chosen cutscene's own fields.</summary>
    [CustomPropertyDrawer(typeof(CutscenePickerAttribute))]
    public class CutscenePickerDrawer : SerializeReferencePickerDrawer {
        protected override Type baseType => typeof(ICutscene);
    }
}

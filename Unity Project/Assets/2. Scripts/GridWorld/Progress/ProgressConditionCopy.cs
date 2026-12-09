using UnityEngine;

namespace GridWorld {
    // Bakes give each record its own copy, so the scene's object and the baked asset never share
    // one instance, as CutsceneCopy does for cutscenes. Nested conditions are copied too.
    static class ProgressConditionCopy {
        public static ProgressCondition Of(ProgressCondition condition) {
            if (condition == null) {
                return null;
            }
            return (ProgressCondition)JsonUtility.FromJson(JsonUtility.ToJson(condition), condition.GetType());
        }
    }
}

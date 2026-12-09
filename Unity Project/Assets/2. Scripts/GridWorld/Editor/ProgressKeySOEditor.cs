using System.Collections.Generic;
using UnityEditor;

namespace GridWorld {
    /// <summary>Warns above a progress key's fields when its ID is badly formed or another key has it.</summary>
    [CustomEditor(typeof(ProgressKeySO))]
    public class ProgressKeySOEditor : Editor {
        // Found once per selection, since searching the project on every repaint is slow. The IDs
        // are read live, so editing either key updates the warning.
        List<ProgressKeySO> keys;

        void OnEnable() {
            keys = ProgressKeyChecks.FindAllInProject();
        }

        public override void OnInspectorGUI() {
            string problem = ProgressKeyChecks.FindProblem((ProgressKeySO)target, keys);
            if (problem != null) {
                EditorGUILayout.HelpBox(problem, MessageType.Error);
            }
            DrawDefaultInspector();
        }
    }
}

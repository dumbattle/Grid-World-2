using System.Collections.Generic;
using UnityEditor;

namespace GridWorld {
    /// <summary>Adds a read-only list of progress values in Play mode.</summary>
    [CustomEditor(typeof(WorldRootBehaviour), true)]
    public class WorldRootBehaviourEditor : Editor {
        // Reused each repaint, so drawing doesn't allocate a new list every frame.
        readonly List<string> sortedIds = new List<string>();
        bool showProgress = true;

        public override void OnInspectorGUI() {
            DrawDefaultInspector();

            var values = ((WorldRootBehaviour)target).GetProgressForDebug();
            if (values == null) {
                return;
            }

            EditorGUILayout.Space();
            showProgress = EditorGUILayout.Foldout(showProgress, $"Progress ({values.Count})", true);
            if (showProgress) {
                sortedIds.Clear();
                sortedIds.AddRange(values.Keys);
                sortedIds.Sort(FeatureIds.comparer);
                using (new EditorGUI.DisabledScope(true)) {
                    EditorGUI.indentLevel++;
                    if (sortedIds.Count == 0) {
                        EditorGUILayout.LabelField("No progress yet.");
                    }
                    foreach (string id in sortedIds) {
                        EditorGUILayout.IntField(id, values[id]);
                    }
                    EditorGUI.indentLevel--;
                }
            }

            // Values change during play, so keep the view current.
            Repaint();
        }
    }
}

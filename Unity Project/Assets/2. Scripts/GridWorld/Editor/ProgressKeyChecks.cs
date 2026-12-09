using System.Collections.Generic;
using UnityEditor;

namespace GridWorld {
    /// <summary>
    /// Finds progress keys with a badly formed ID, or an ID another key shares, ignoring case. Two
    /// keys with one ID would read and write the same value. Check World Loading reports these for
    /// every key in the project, and the key's Inspector shows its own.
    /// </summary>
    public static class ProgressKeyChecks {
        /// <summary>One message per bad ID and per shared ID. Empty if nothing is wrong.</summary>
        public static List<string> FindProblems(IReadOnlyList<ProgressKeySO> keys) {
            var problems = new List<string>();
            var id2keys = new Dictionary<string, List<ProgressKeySO>>(FeatureIds.comparer);
            var ids = new List<string>();

            foreach (var key in keys) {
                if (key == null) {
                    continue;
                }
                string error = FeatureIds.FindFormatError(key.keyId);
                if (error != null) {
                    problems.Add($"Progress key '{key.name}' has a bad ID. {error}");
                    continue;
                }
                if (!id2keys.TryGetValue(key.keyId, out var sharing)) {
                    sharing = new List<ProgressKeySO>();
                    id2keys.Add(key.keyId, sharing);
                    ids.Add(key.keyId);
                }
                sharing.Add(key);
            }

            foreach (var id in ids) {
                var sharing = id2keys[id];
                if (sharing.Count > 1) {
                    problems.Add($"Progress keys {NameList(sharing)} share the ID '{id}', so they'd share a value.");
                }
            }
            return problems;
        }

        /// <summary>What's wrong with <paramref name="key"/>'s ID among <paramref name="keys"/>, or null.</summary>
        public static string FindProblem(ProgressKeySO key, IReadOnlyList<ProgressKeySO> keys) {
            string error = FeatureIds.FindFormatError(key.keyId);
            if (error != null) {
                return error;
            }
            var others = new List<ProgressKeySO>();
            foreach (var other in keys) {
                if (other != null && other != key && FeatureIds.comparer.Equals(other.keyId, key.keyId)) {
                    others.Add(other);
                }
            }
            return others.Count == 0 ? null : $"{NameList(others)} also uses this ID, so they'd share a value.";
        }

        /// <summary>Every progress key asset in the project.</summary>
        public static List<ProgressKeySO> FindAllInProject() {
            var keys = new List<ProgressKeySO>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(ProgressKeySO)}")) {
                var key = AssetDatabase.LoadAssetAtPath<ProgressKeySO>(AssetDatabase.GUIDToAssetPath(guid));
                if (key != null) {
                    keys.Add(key);
                }
            }
            return keys;
        }

        static string NameList(List<ProgressKeySO> keys) {
            var names = new List<string>();
            foreach (var key in keys) {
                names.Add($"'{key.name}'");
            }
            return string.Join(", ", names);
        }
    }
}

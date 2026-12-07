using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Grid World → Import Dialogue…: reads a dialogue file, lists what it would create and change,
    /// and writes the <see cref="DialogueSO"/> assets only if confirmed.
    /// </summary>
    public static class DialogueImportMenu {
        const int MaxDialogLines = 12;
        const string Title = "Import Dialogue";

        [MenuItem("Grid World/Import Dialogue…")]
        static void ImportFromMenu() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                EditorUtility.DisplayDialog(Title, "Leave Play mode first.", "OK");
                return;
            }
            var folder = Directory.Exists(MapPaths.dialogue) ? MapPaths.dialogue : MapPaths.root;
            var path = EditorUtility.OpenFilePanel(Title, folder, "txt");
            if (string.IsNullOrEmpty(path)) {
                return;
            }
            var name = Path.GetFileName(path);

            var errors = new List<string>();
            var file = DialogueFileParser.Parse(File.ReadAllText(path), name, errors);
            if (errors.Count > 0) {
                Fail(errors);
                return;
            }
            var plan = DialogueImporter.Prepare(file);
            if (plan.errors.Count > 0) {
                Fail(plan.errors);
                return;
            }

            var changes = Describe(plan, out int created, out int updated, out int unchanged);
            if (created + updated == 0) {
                EditorUtility.DisplayDialog(Title, $"All {unchanged} dialogues in {name} already match their assets.", "OK");
                return;
            }

            foreach (var line in changes) {
                Debug.Log($"{Title}: {line}");
            }
            var summary = new StringBuilder($"Import {name}? It creates {created} and updates {updated} dialogues, and leaves {unchanged} unchanged.");
            summary.Append(Lines("\n\n", changes));
            summary.Append("\n\nAssets are saved as they're written. Undo reverts updates, but not new assets.");
            if (!EditorUtility.DisplayDialog(Title, summary.ToString(), "Import", "Cancel")) {
                return;
            }

            DialogueImporter.Commit(plan);
            Debug.Log($"Imported {name}: created {created} and updated {updated} dialogues.");
        }

        static List<string> Describe(DialogueImportPlan plan, out int created, out int updated, out int unchanged) {
            created = 0;
            updated = 0;
            unchanged = 0;
            var lines = new List<string>();
            foreach (var item in plan.items) {
                var assetName = Path.GetFileNameWithoutExtension(item.entry.assetPath);
                if (item.isNew) {
                    created++;
                    var choices = item.content.choices.Count > 0 ? $" and {item.content.choices.Count} choices" : "";
                    lines.Add($"{assetName}: new, with {item.content.pages.Count} pages{choices}");
                    continue;
                }
                if (item.changes.Count == 0) {
                    unchanged++;
                    continue;
                }
                updated++;
                foreach (var change in item.changes) {
                    lines.Add($"{assetName} {change}");
                }
            }
            return lines;
        }

        static void Fail(List<string> errors) {
            foreach (var line in errors) {
                Debug.LogError($"{Title}: {line}");
            }
            EditorUtility.DisplayDialog(Title, "Nothing was imported.\n\n" + Lines("", errors), "OK");
        }

        /// <summary>Up to <see cref="MaxDialogLines"/> lines after a heading, or nothing if there are none.</summary>
        static string Lines(string heading, List<string> lines) {
            if (lines.Count == 0) {
                return "";
            }
            var shown = lines.Count > MaxDialogLines ? lines.GetRange(0, MaxDialogLines) : lines;
            var more = lines.Count > MaxDialogLines ? $"\n…and {lines.Count - MaxDialogLines} more in the Console." : "";
            return heading + string.Join("\n", shown) + more;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Builds a new area from a spec, or applies a spec to an existing area, after reading the spec
    /// and its legend. Problems, and the changes to confirm, show in dialogs. The
    /// <see cref="AuthoringWindow"/>'s Build and Apply buttons run these.
    /// </summary>
    public static class MapSpecCommands {
        const int MaxDialogLines = 8;
        const string BuildTitle = "Build Area from Spec";
        const string ApplyTitle = "Apply Spec to Area";

        public static void Build(string path) {
            if (IsPlaying(BuildTitle)) {
                return;
            }

            var errors = new List<string>();
            var spec = Read(path, errors, out var legend);
            if (errors.Count == 0) {
                // Unity can't add a scene next to an untitled one, so that case replaces the open scenes.
                bool additive = !NewAreaCreator.HasUntitledScene();
                if (!additive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                    return;
                }
                errors = MapSpecChecks.Find(spec, legend, MapSpecMode.Build, additive);
                if (errors.Count == 0) {
                    var area = MapSpecBuilder.Build(spec, legend, additive);
                    if (area != null) {
                        Selection.activeGameObject = area.gameObject;
                        Debug.Log($"Built area '{spec.id}' from {Path.GetFileName(path)}.");
                    }
                    return;
                }
            }
            ShowErrors(BuildTitle, "Can't build area from spec", errors);
        }

        public static void Apply(string path) {
            if (IsPlaying(ApplyTitle)) {
                return;
            }

            var errors = new List<string>();
            var spec = Read(path, errors, out var legend);
            if (errors.Count > 0) {
                ShowErrors(ApplyTitle, "Can't apply spec", errors);
                return;
            }

            var plan = MapSpecApplier.Prepare(spec, legend);
            if (plan.errors.Count > 0) {
                ShowErrors(ApplyTitle, "Can't apply spec", plan.errors);
                return;
            }
            var warnings = plan.warnings;
            foreach (var warning in warnings) {
                Debug.LogWarning($"Apply {Path.GetFileName(path)}: {warning}");
            }

            if (!plan.hasChanges) {
                MapSpecApplier.Cancel(plan);
                EditorUtility.DisplayDialog(ApplyTitle, $"'{spec.id}' already matches the spec." + Lines("\n\nWarnings:\n", warnings), "OK");
                return;
            }

            var changes = plan.changes;
            var summary = new StringBuilder($"Apply {Path.GetFileName(path)} to '{spec.id}'?\n");
            foreach (var layer in LayersChanged(changes)) {
                summary.Append($"\n{layer}: {changes.CountOn(layer)} cells");
            }
            summary.Append(Lines("\n\nWarnings:\n", warnings));
            summary.Append("\n\nThe scene stays unsaved, and Undo reverts it.");
            if (!EditorUtility.DisplayDialog(ApplyTitle, summary.ToString(), "Apply", "Cancel")) {
                MapSpecApplier.Cancel(plan);
                return;
            }

            MapSpecApplier.Commit(plan);
            Selection.activeGameObject = plan.area.gameObject;
            Debug.Log($"Applied {Path.GetFileName(path)} to '{spec.id}': {changes.changes.Count} cells changed. Save the scene to bake them.");
        }

        /// <summary>What <see cref="Apply"/> would change, without changing it. Opens the area's scene only for the check.</summary>
        public static AuthoringCheck Check(string path) {
            var errors = new List<string>();
            var spec = Read(path, errors, out var legend);
            if (errors.Count > 0) {
                return AuthoringCheck.Failed(errors);
            }
            var plan = MapSpecApplier.Prepare(spec, legend);
            if (plan.errors.Count > 0) {
                return AuthoringCheck.Failed(plan.errors);
            }
            MapSpecApplier.Cancel(plan);

            var details = new List<string>();
            if (!plan.hasChanges) {
                details.AddRange(plan.warnings);
                return AuthoringCheck.Of(AuthoringCheckState.UpToDate, "up to date", details);
            }
            foreach (var layer in LayersChanged(plan.changes)) {
                details.Add($"{layer}: {plan.changes.CountOn(layer)} cells");
            }
            details.AddRange(plan.warnings);
            return AuthoringCheck.Of(AuthoringCheckState.Changes, $"{plan.changes.changes.Count} cells change", details);
        }

        /// <summary>Parses a spec file and the legend it names, adding every problem to the list.</summary>
        public static MapSpec Read(string specPath, List<string> errors, out MapLegend legend) {
            legend = null;
            var spec = MapSpecParser.Parse(File.ReadAllText(specPath), Path.GetFileName(specPath), errors);
            if (spec == null) {
                return null;
            }

            var legendPath = MapPaths.Legend(spec.legend);
            if (!File.Exists(legendPath)) {
                errors.Add($"{spec.source}: legend '{spec.legend}' not found at {legendPath}.");
                return spec;
            }
            legend = MapSpecParser.ParseLegend(File.ReadAllText(legendPath), Path.GetFileName(legendPath), errors);
            if (legend != null) {
                MapSpecParser.CheckAgainstLegend(spec, legend, errors);
            }
            return spec;
        }

        static bool IsPlaying(string title) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                EditorUtility.DisplayDialog(title, "Leave Play mode first.", "OK");
                return true;
            }
            return false;
        }

        static List<string> LayersChanged(MapSpecChanges changes) {
            var layers = new List<string>();
            foreach (var change in changes.changes) {
                if (!layers.Contains(change.layer)) {
                    layers.Add(change.layer);
                }
            }
            return layers;
        }

        static void ShowErrors(string title, string prefix, List<string> errors) {
            foreach (var error in errors) {
                Debug.LogError($"{prefix}: {error}");
            }
            EditorUtility.DisplayDialog(title, Lines("", errors), "OK");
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

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GridWorld {
    // Check Changes: runs each file's Check and shows the result on its row. A result is kept with
    // the file's write time, so editing the file marks it out of date. Changes made in a scene by
    // hand aren't noticed, which is why the toolbar shows when the last check ran.
    public partial class AuthoringWindow {
        const int MaxTooltipLines = 12;

        class CheckEntry {
            public AuthoringCheck check;
            public DateTime writeTime;
        }

        readonly Dictionary<string, CheckEntry> path2check = new Dictionary<string, CheckEntry>();
        DateTime? lastCheck;
        static GUIStyle upToDateStyle;
        static GUIStyle changesStyle;
        static GUIStyle problemStyle;
        static GUIStyle staleStyle;

        void CheckAll() {
            path2check.Clear();
            var jobs = new List<KeyValuePair<AuthoringArea, List<AuthoringFile>>>();
            int total = index.dialogue.Count + index.assets.Count;
            foreach (var world in index.worlds) {
                foreach (var area in world.areas) {
                    if (area.exists && area.specs.Count + area.edits.Count > 0) {
                        var files = new List<AuthoringFile>(area.specs);
                        files.AddRange(area.edits);
                        jobs.Add(new KeyValuePair<AuthoringArea, List<AuthoringFile>>(area, files));
                        total += files.Count;
                    }
                }
            }

            int done = 0;
            try {
                foreach (var job in jobs) {
                    // Opened once for all the area's files, rather than by each file's check.
                    var scene = OpenForCheck(job.Key.scenePath, out bool opened);
                    try {
                        foreach (var file in job.Value) {
                            EditorUtility.DisplayProgressBar("Check Changes", file.name, (float)done++ / total);
                            Store(file, CanCheck(scene) ? RunCheck(file) : UntitledSceneSkip());
                        }
                    }
                    finally {
                        if (opened && scene.isLoaded) {
                            EditorSceneManager.CloseScene(scene, true);
                        }
                    }
                }
                // Asset files first, as Import runs them first.
                foreach (var file in index.assets) {
                    EditorUtility.DisplayProgressBar("Check Changes", file.name, (float)done++ / total);
                    Store(file, RunCheck(file));
                }
                foreach (var file in index.dialogue) {
                    EditorUtility.DisplayProgressBar("Check Changes", file.name, (float)done++ / total);
                    Store(file, RunCheck(file));
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
            lastCheck = DateTime.Now;
        }

        /// <summary>Checks one file again after its command ran, if it was checked before.</summary>
        void CheckOne(string path) {
            if (!path2check.ContainsKey(path)) {
                return;
            }
            path2check.Remove(path);
            var file = FindCheckable(path, out var area);
            if (file != null) {
                bool canCheck = area == null || CanCheck(SceneOf(area.scenePath));
                Store(file, canCheck ? RunCheck(file) : UntitledSceneSkip());
            }
            Repaint();
        }

        // Specs for areas that aren't built and files that can't go under an area have nothing to
        // check. The area is null for a dialogue or asset file.
        AuthoringFile FindCheckable(string path, out AuthoringArea area) {
            foreach (var world in index.worlds) {
                foreach (var candidate in world.areas) {
                    if (!candidate.exists) {
                        continue;
                    }
                    var file = candidate.specs.Find(f => f.path == path) ?? candidate.edits.Find(f => f.path == path);
                    if (file != null) {
                        area = candidate;
                        return file;
                    }
                }
            }
            area = null;
            return index.dialogue.Find(f => f.path == path) ?? index.assets.Find(f => f.path == path);
        }

        static Scene SceneOf(string scenePath) {
            return string.IsNullOrEmpty(scenePath) ? default : SceneManager.GetSceneByPath(scenePath);
        }

        // Unity can't open a scene beside an untitled one, so only an area whose scene is already
        // open can be checked then. Any other reason a scene can't open is the file's own error.
        static bool CanCheck(Scene areaScene) {
            return areaScene.isLoaded || !NewAreaCreator.HasUntitledScene();
        }

        static AuthoringCheck UntitledSceneSkip() {
            var details = new List<string> { "Unity can't open the area's scene next to an untitled scene. Save the untitled scene, then check again." };
            return AuthoringCheck.Of(AuthoringCheckState.Skipped, "can't check: untitled scene open", details);
        }

        static Scene OpenForCheck(string scenePath, out bool opened) {
            opened = false;
            var scene = SceneOf(scenePath);
            if (scene.isLoaded || !File.Exists(scenePath ?? "") || NewAreaCreator.HasUntitledScene()) {
                // The file's own check reports why it couldn't open the scene.
                return scene;
            }
            opened = true;
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }

        static AuthoringCheck RunCheck(AuthoringFile file) {
            try {
                switch (file.kind) {
                    case AuthoringFileKind.Spec:
                        return MapSpecCommands.Check(file.path);
                    case AuthoringFileKind.Edit:
                        return FeatureEditCommands.Check(file.path);
                    case AuthoringFileKind.Asset:
                        return AssetFileImportCommands.Check(file.path);
                    default:
                        return DialogueImportCommands.Check(file.path);
                }
            }
            catch (Exception e) {
                Debug.LogException(e);
                return AuthoringCheck.Failed(new List<string> { $"{file.name}: the check threw {e.GetType().Name}: {e.Message}" });
            }
        }

        void Store(AuthoringFile file, AuthoringCheck check) {
            path2check[file.path] = new CheckEntry { check = check, writeTime = WriteTime(file.path) };
            if (check.state == AuthoringCheckState.Error) {
                foreach (var line in check.details) {
                    Debug.LogError($"Check Changes: {line}");
                }
            }
        }

        /// <summary>The first problem a fresh check found, or null, for the box under the file's row.</summary>
        string CheckError(AuthoringFile file) {
            if (!TryGetCheck(file, out var check, out bool stale) || stale || check.state != AuthoringCheckState.Error || check.details.Count == 0) {
                return null;
            }
            var more = check.details.Count > 1 ? $"\n…and {check.details.Count - 1} more in the Console." : "";
            return check.details[0] + more;
        }

        static DateTime WriteTime(string path) {
            return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
        }

        bool TryGetCheck(AuthoringFile file, out AuthoringCheck check, out bool stale) {
            check = null;
            stale = false;
            if (!path2check.TryGetValue(file.path, out var entry)) {
                return false;
            }
            check = entry.check;
            stale = entry.writeTime != WriteTime(file.path);
            return true;
        }

        /// <summary>Unchecked and out-of-date files count as pending, so filtering never hides an unknown.</summary>
        bool IsPending(AuthoringFile file) {
            if (!TryGetCheck(file, out var check, out bool stale)) {
                return true;
            }
            return stale || check.isPending;
        }

        void DrawStatus(AuthoringFile file) {
            if (!TryGetCheck(file, out var check, out bool stale)) {
                return;
            }
            MakeStyles();
            if (stale) {
                GUILayout.Label(new GUIContent("file changed since check", "Press Check Changes again."), staleStyle);
                return;
            }
            var style = check.state == AuthoringCheckState.UpToDate ? upToDateStyle
                : check.state == AuthoringCheckState.Changes ? changesStyle
                : check.state == AuthoringCheckState.Skipped ? staleStyle
                : problemStyle;
            GUILayout.Label(new GUIContent(check.summary, Tooltip(check.details)), style);
        }

        static string Tooltip(List<string> lines) {
            if (lines.Count <= MaxTooltipLines) {
                return string.Join("\n", lines);
            }
            return string.Join("\n", lines.GetRange(0, MaxTooltipLines)) + $"\n…and {lines.Count - MaxTooltipLines} more";
        }

        static void MakeStyles() {
            if (upToDateStyle != null) {
                return;
            }
            upToDateStyle = Colored(new Color(0.35f, 0.7f, 0.35f));
            changesStyle = Colored(new Color(0.9f, 0.7f, 0.2f));
            problemStyle = Colored(new Color(0.9f, 0.35f, 0.3f));
            staleStyle = Colored(Color.gray);
        }

        static GUIStyle Colored(Color color) {
            var style = new GUIStyle(EditorStyles.miniLabel);
            style.normal.textColor = color;
            style.hover.textColor = color;
            return style;
        }
    }
}

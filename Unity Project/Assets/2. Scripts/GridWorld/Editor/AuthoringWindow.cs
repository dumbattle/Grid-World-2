using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GridWorld {
    /// <summary>
    /// Grid World → Authoring: the text files in <c>Maps/</c>, with each spec and edit file under the
    /// area its header names, grouped by world. Build, Apply, and Import run the same checks and
    /// confirm dialogs as before, Check Changes shows what each file would do, and the toolbar runs
    /// the whole-world commands.
    /// </summary>
    public partial class AuthoringWindow : EditorWindow {
        const float KindWidth = 56f;
        const float ButtonWidth = 60f;
        const float SmallButtonWidth = 42f;

        AuthoringIndex index;
        Vector2 scroll;
        [SerializeField] AuthoringFilter filter = new AuthoringFilter();
        // Worlds are open unless folded, so a new world shows its areas.
        readonly HashSet<string> foldedWorlds = new HashSet<string>();
        bool problemsFolded;
        bool dialogueFolded;
        bool assetsFolded;

        [MenuItem("Grid World/Authoring")]
        static void Open() {
            GetWindow<AuthoringWindow>("Authoring");
        }

        void OnEnable() {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            Refresh();
        }

        void OnDisable() {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneClosed -= OnSceneClosed;
        }

        // Files may have changed outside Unity, such as Claude writing a new one.
        void OnFocus() {
            Refresh();
        }

        void OnSceneOpened(Scene scene, OpenSceneMode mode) {
            Repaint();
        }

        void OnSceneClosed(Scene scene) {
            Repaint();
        }

        /// <summary>Re-reads the world data and the files' headers. Doesn't check for changes.</summary>
        void Refresh() {
            var worlds = new List<AuthoringWorld>();
            foreach (var guid in AssetDatabase.FindAssets($"t:{nameof(WorldDataSO)}")) {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<WorldDataSO>(path);
                if (data == null) {
                    continue;
                }
                var world = new AuthoringWorld { path = path, name = data.name };
                foreach (var area in data.areas) {
                    if (area != null) {
                        world.areas.Add(new AuthoringArea { areaId = area.areaId, scenePath = area.scenePath, interior = area.isInterior, exists = true });
                    }
                }
                worlds.Add(world);
            }
            index = AuthoringIndex.Build(worlds, AuthoringIndex.ReadFolders(MapPaths.areas, MapPaths.edits, MapPaths.dialogue, MapPaths.assets));
            Repaint();
        }

        void OnGUI() {
            DrawToolbar();
            DrawFilterBar();
            if (index == null) {
                return;
            }

            if (NewAreaCreator.HasUntitledScene()) {
                EditorGUILayout.HelpBox("An untitled scene is open. Save it before checking or applying specs and edit files, unless the area's scene is already open, because Unity can't open another scene beside it. Dialogue and asset files work as usual.", MessageType.Warning);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (index.worlds.Count == 0) {
                EditorGUILayout.HelpBox("There's no world data asset. Make one with New Area.", MessageType.Info);
            }
            foreach (var world in index.worlds) {
                DrawWorld(world);
            }
            DrawFileSection(index.problems, "Files that can't go under an area", ref problemsFolded, null, null);
            // Before dialogue, since dialogues name speakers.
            DrawFileSection(index.assets, "Asset files", ref assetsFolded, "Import", file => AssetFileImportCommands.Import(file.path));
            DrawFileSection(index.dialogue, "Dialogue", ref dialogueFolded, "Import", file => DialogueImportCommands.Import(file.path));
            EditorGUILayout.EndScrollView();
        }

        void DrawToolbar() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button(new GUIContent("Refresh", "Re-read the files and world data"), EditorStyles.toolbarButton)) {
                Refresh();
            }
            if (GUILayout.Button(new GUIContent("Check Changes", "Work out what every file would change, opening closed area scenes for a moment"), EditorStyles.toolbarButton)) {
                Run(CheckAll);
            }
            if (lastCheck.HasValue) {
                GUILayout.Label($"checked {lastCheck.Value:HH:mm}", EditorStyles.miniLabel);
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Bake All", EditorStyles.toolbarButton)) {
                Run(AreaBakeTriggers.BakeAllAndReport);
            }
            if (GUILayout.Button("Check World Loading", EditorStyles.toolbarButton)) {
                Run(WorldLoadCheck.CheckAllWorlds);
            }
            if (GUILayout.Button("Export All Previews", EditorStyles.toolbarButton)) {
                Run(AreaPreviewExporter.ExportAll);
            }
            if (GUILayout.Button("Show Maps Folder", EditorStyles.toolbarButton)) {
                EditorUtility.RevealInFinder(MapPaths.root);
            }
            EditorGUILayout.EndHorizontal();
        }

        void DrawFilterBar() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            filter.search = EditorGUILayout.TextField(filter.search, EditorStyles.toolbarSearchField);
            filter.onlyAreasWithFiles = GUILayout.Toggle(filter.onlyAreasWithFiles, "Only areas with files", EditorStyles.toolbarButton);
            filter.onlyPending = GUILayout.Toggle(filter.onlyPending, new GUIContent("Only pending", "Hide files that a check found up to date"), EditorStyles.toolbarButton);
            EditorGUILayout.EndHorizontal();
        }

        void DrawWorld(AuthoringWorld world) {
            var shown = new List<KeyValuePair<AuthoringArea, List<AuthoringFile>>>();
            foreach (var area in world.areas) {
                var files = filter.FilesToShow(area, IsPending);
                if (files != null) {
                    shown.Add(new KeyValuePair<AuthoringArea, List<AuthoringFile>>(area, files));
                }
            }

            bool folded = foldedWorlds.Contains(world.path);
            bool open = EditorGUILayout.Foldout(!folded, $"{world.name} ({shown.Count} of {world.areas.Count} areas)", true, EditorStyles.foldoutHeader);
            if (open == folded) {
                if (open) {
                    foldedWorlds.Remove(world.path);
                }
                else {
                    foldedWorlds.Add(world.path);
                }
            }
            if (open) {
                foreach (var pair in shown) {
                    DrawArea(pair.Key, pair.Value);
                }
            }
            EditorGUILayout.Space();
        }

        void DrawArea(AuthoringArea area, List<AuthoringFile> files) {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            var scene = string.IsNullOrEmpty(area.scenePath) ? default : SceneManager.GetSceneByPath(area.scenePath);
            var tags = new List<string>();
            if (!area.exists) {
                tags.Add("not built");
            }
            if (area.interior) {
                tags.Add("interior");
            }
            if (scene.isLoaded) {
                tags.Add("open");
            }
            GUILayout.Label(area.areaId, EditorStyles.boldLabel);
            if (tags.Count > 0) {
                GUILayout.Label(string.Join(", ", tags), EditorStyles.miniLabel);
            }
            GUILayout.FlexibleSpace();
            if (area.exists && scene.isLoaded && GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(ButtonWidth))) {
                SelectArea(scene, area.areaId);
            }
            if (area.exists && !scene.isLoaded && File.Exists(area.scenePath ?? "") && GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(ButtonWidth))) {
                Run(() => OpenScene(area.scenePath));
            }
            var preview = Path.Combine(MapPaths.previews, area.areaId + ".png");
            if (File.Exists(preview) && GUILayout.Button("Preview", EditorStyles.miniButton, GUILayout.Width(ButtonWidth))) {
                EditorUtility.OpenWithDefaultApp(preview);
            }
            EditorGUILayout.EndHorizontal();

            foreach (var file in files) {
                if (file.kind == AuthoringFileKind.Edit) {
                    DrawFileRow(file, "Apply", () => FeatureEditCommands.Apply(file.path));
                }
                else if (area.exists) {
                    DrawFileRow(file, "Apply", () => MapSpecCommands.Apply(file.path));
                }
                else {
                    DrawFileRow(file, "Build", () => MapSpecCommands.Build(file.path));
                }
            }

            EditorGUILayout.EndVertical();
        }

        void DrawFileSection(List<AuthoringFile> files, string title, ref bool folded, string actionLabel, Action<AuthoringFile> action) {
            var shown = files.FindAll(f => filter.Shows(f, IsPending));
            if (shown.Count == 0 && action == null) {
                return;
            }
            folded = !EditorGUILayout.Foldout(!folded, $"{title} ({shown.Count} of {files.Count} files)", true, EditorStyles.foldoutHeader);
            if (!folded) {
                foreach (var file in shown) {
                    DrawFileRow(file, actionLabel, action == null ? (Action)null : () => action(file));
                }
            }
            EditorGUILayout.Space();
        }

        /// <summary>A file's kind, name, status, and buttons, then its error. With no action, there's no main button.</summary>
        void DrawFileRow(AuthoringFile file, string actionLabel, Action action) {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(KindLabel(file.kind), EditorStyles.miniLabel, GUILayout.Width(KindWidth));
            var detail = file.error != null ? ""
                : file.kind == AuthoringFileKind.Dialogue ? $"  ({file.dialogueCount} dialogues)"
                : file.kind == AuthoringFileKind.Asset ? $"  ({file.assetCount} assets)"
                : "";
            GUILayout.Label(new GUIContent(file.name + detail, file.path));
            DrawStatus(file);
            GUILayout.FlexibleSpace();
            if (action != null && GUILayout.Button(actionLabel, EditorStyles.miniButton, GUILayout.Width(ButtonWidth))) {
                Run(() => {
                    action();
                    Refresh();
                    CheckOne(file.path);
                });
            }
            if (GUILayout.Button(new GUIContent("Edit", "Open in your text editor"), EditorStyles.miniButton, GUILayout.Width(SmallButtonWidth))) {
                EditorUtility.OpenWithDefaultApp(file.path);
            }
            if (GUILayout.Button(new GUIContent("Show", "Show in the file browser"), EditorStyles.miniButton, GUILayout.Width(SmallButtonWidth))) {
                EditorUtility.RevealInFinder(file.path);
            }
            EditorGUILayout.EndHorizontal();
            var error = file.error ?? CheckError(file);
            if (error != null) {
                EditorGUILayout.HelpBox(error, MessageType.Error);
            }
        }

        static string KindLabel(AuthoringFileKind kind) {
            switch (kind) {
                case AuthoringFileKind.Spec:
                    return "Spec";
                case AuthoringFileKind.Edit:
                    return "Edits";
                case AuthoringFileKind.Asset:
                    return "Assets";
                default:
                    return "Dialogue";
            }
        }

        // Commands open scenes and show dialogs, which break the layout if they run inside OnGUI.
        void Run(Action action) {
            EditorApplication.delayCall += () => {
                action();
                Refresh();
            };
        }

        static void SelectArea(Scene scene, string areaId) {
            var area = MapSpecApplier.FindInScene(scene, areaId);
            if (area == null) {
                return;
            }
            Selection.activeGameObject = area.gameObject;
            EditorGUIUtility.PingObject(area.gameObject);
        }

        static void OpenScene(string path) {
            if (NewAreaCreator.HasUntitledScene()) {
                EditorUtility.DisplayDialog("Open Scene", "Unity can't open another scene next to an untitled one. Save it first.", "OK");
                return;
            }
            EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }
    }
}

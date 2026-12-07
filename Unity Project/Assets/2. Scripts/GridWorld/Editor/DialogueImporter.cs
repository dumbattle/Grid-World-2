using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Imports a parsed dialogue file into <see cref="DialogueSO"/> assets. <see cref="Prepare"/>
    /// resolves names and works out the changes without writing anything, and <see cref="Commit"/>
    /// writes them. A dialogue in the file replaces the whole asset.
    /// </summary>
    public static class DialogueImporter {
        public const string UndoName = "Import Dialogue";

        public static DialogueImportPlan Prepare(DialogueFile file) {
            var plan = new DialogueImportPlan { file = file };
            var speakers = new SpeakerFinder();
            foreach (var entry in file.dialogues) {
                string where = $"{file.source}:{entry.line}";
                var item = new DialogueImportItem { entry = entry };

                var existingAsset = AssetDatabase.LoadMainAssetAtPath(entry.assetPath);
                if (existingAsset != null && !(existingAsset is DialogueSO)) {
                    plan.errors.Add($"{where}: '{entry.assetPath}' is a {existingAsset.GetType().Name}, not a dialogue.");
                    continue;
                }
                item.existing = existingAsset as DialogueSO;
                if (item.existing == null) {
                    var folder = Path.GetDirectoryName(entry.assetPath).Replace('\\', '/');
                    if (!AssetDatabase.IsValidFolder(folder)) {
                        plan.errors.Add($"{where}: there's no folder '{folder}' for '{entry.assetPath}'. Create it first.");
                        continue;
                    }
                }

                item.content = Resolve(entry, file.source, speakers, plan.errors);
                if (item.existing != null) {
                    item.changes = DialogueChanges.Describe(DialogueContent.From(item.existing), item.content);
                }
                plan.items.Add(item);
            }
            return plan;
        }

        /// <summary>Creates missing assets and updates changed ones, saving them. Undo reverts the updates.</summary>
        public static void Commit(DialogueImportPlan plan) {
            if (plan.errors.Count > 0) {
                throw new InvalidOperationException("Can't import a dialogue file with errors.");
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            foreach (var item in plan.items) {
                if (!item.hasChanges) {
                    continue;
                }
                if (item.isNew) {
                    var asset = ScriptableObject.CreateInstance<DialogueSO>();
                    var serialized = new SerializedObject(asset);
                    item.content.WriteTo(serialized);
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.CreateAsset(asset, item.entry.assetPath);
                    item.existing = asset;
                }
                else {
                    var serialized = new SerializedObject(item.existing);
                    item.content.WriteTo(serialized);
                    serialized.ApplyModifiedProperties();
                    AssetDatabase.SaveAssetIfDirty(item.existing);
                }
            }
            Undo.CollapseUndoOperations(group);
        }

        static DialogueContent Resolve(DialogueEntry entry, string source, SpeakerFinder speakers, List<string> errors) {
            string where = $"{source}:{entry.line}";
            var content = new DialogueContent {
                speaker = speakers.Find(entry.speaker, where, errors),
                position = entry.position,
                choices = new List<string>(entry.choices),
                cancelChoice = entry.cancelChoice,
            };
            foreach (var page in entry.pages) {
                string pageWhere = $"{source}:{page.line}";
                content.pages.Add(new DialoguePageContent {
                    text = page.text,
                    speaker = speakers.Find(page.speaker, pageWhere, errors),
                    expression = page.expression,
                    name = page.name,
                    icon = FindIcon(page.icon, pageWhere, errors),
                    hideName = page.hideName,
                    hideIcon = page.hideIcon,
                });
            }
            return content;
        }

        /// <summary>
        /// A sprite from 'path' or 'path#SpriteName'. A path alone works only when the asset has
        /// exactly one sprite.
        /// </summary>
        static Sprite FindIcon(string icon, string where, List<string> errors) {
            if (icon == null) {
                return null;
            }
            int hash = icon.LastIndexOf('#');
            var path = hash >= 0 ? icon.Substring(0, hash) : icon;
            var spriteName = hash >= 0 ? icon.Substring(hash + 1) : null;

            var sprites = new List<Sprite>();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path)) {
                if (asset is Sprite sprite) {
                    sprites.Add(sprite);
                }
            }
            if (sprites.Count == 0) {
                errors.Add($"{where}: there's no sprite at '{path}'.");
                return null;
            }
            if (spriteName == null) {
                if (sprites.Count == 1) {
                    return sprites[0];
                }
                errors.Add($"{where}: '{path}' has {sprites.Count} sprites. Name one with '{path}#SpriteName'.");
                return null;
            }
            foreach (var sprite in sprites) {
                if (sprite.name == spriteName) {
                    return sprite;
                }
            }
            errors.Add($"{where}: '{path}' has no sprite called '{spriteName}'.");
            return null;
        }

        /// <summary>Finds speakers by asset path, or by file name across every <see cref="SpeakerSO"/>.</summary>
        class SpeakerFinder {
            Dictionary<string, List<string>> name2paths;

            public SpeakerSO Find(string speaker, string where, List<string> errors) {
                if (speaker == null) {
                    return null;
                }
                if (speaker.Contains("/")) {
                    var atPath = AssetDatabase.LoadAssetAtPath<SpeakerSO>(speaker);
                    if (atPath == null) {
                        errors.Add($"{where}: there's no speaker at '{speaker}'.");
                    }
                    return atPath;
                }

                if (name2paths == null) {
                    name2paths = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(SpeakerSO))) {
                        var path = AssetDatabase.GUIDToAssetPath(guid);
                        var name = Path.GetFileNameWithoutExtension(path);
                        if (!name2paths.TryGetValue(name, out var paths)) {
                            paths = new List<string>();
                            name2paths[name] = paths;
                        }
                        paths.Add(path);
                    }
                }
                if (!name2paths.TryGetValue(speaker, out var found)) {
                    errors.Add($"{where}: there's no speaker called '{speaker}'.");
                    return null;
                }
                if (found.Count > 1) {
                    errors.Add($"{where}: more than one speaker is called '{speaker}': {string.Join(", ", found)}. Give its full path.");
                    return null;
                }
                return AssetDatabase.LoadAssetAtPath<SpeakerSO>(found[0]);
            }
        }
    }
}

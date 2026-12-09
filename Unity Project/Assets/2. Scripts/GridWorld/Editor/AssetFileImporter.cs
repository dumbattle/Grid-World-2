using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GridWorld {
    /// <summary>
    /// Imports a parsed asset file into ScriptableObject assets. <see cref="Prepare"/> checks every
    /// field on a scratch copy of each asset and works out the changes without writing anything, and
    /// <see cref="Commit"/> creates the missing assets, then writes the fields. Fields the file
    /// doesn't list keep their values, and a new asset starts from its defaults.
    /// </summary>
    public static class AssetFileImporter {
        public const string UndoName = "Import Asset File";

        // The classes asset files can write. A game's own class is added here when one needs it.
        static readonly Type[] importableTypes = { typeof(EntityDefinitionSO), typeof(SpeakerSO), typeof(ProgressKeySO) };

        public static IReadOnlyList<Type> types => importableTypes;

        public static AssetFileImportPlan Prepare(AssetFile file) {
            var plan = new AssetFileImportPlan { file = file };
            // Assets the file creates, so other assets in it can refer to them before they exist.
            var newPath2type = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in file.assets) {
                var item = Resolve(entry, file.source, plan.errors);
                if (item == null) {
                    continue;
                }
                if (item.isNew) {
                    newPath2type[entry.assetPath] = item.type;
                }
                plan.items.Add(item);
            }
            foreach (var item in plan.items) {
                DryRun(item, file.source, newPath2type, plan.errors);
            }
            CheckKeys(plan);
            return plan;
        }

        /// <summary>Creates missing assets, then writes every field, saving the assets. Undo reverts the updates.</summary>
        public static void Commit(AssetFileImportPlan plan) {
            if (plan.errors.Count > 0) {
                throw new InvalidOperationException("Can't import an asset file with errors.");
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            // All of them first, so a field can refer to any asset in the file.
            foreach (var item in plan.items) {
                if (item.isNew) {
                    item.asset = ScriptableObject.CreateInstance(item.type);
                    AssetDatabase.CreateAsset(item.asset, item.entry.assetPath);
                }
            }
            foreach (var item in plan.items) {
                if (!item.hasChanges) {
                    continue;
                }
                var serialized = new SerializedObject(item.asset);
                foreach (var field in item.entry.fields) {
                    var property = FeatureEditApplier.FindProperty(serialized, field.path, out string error);
                    error = error ?? FeatureEditValues.Write(property, Tokens(property, field.value));
                    if (error != null) {
                        throw new InvalidOperationException($"{plan.file.source}:{field.line}: {item.type.Name} {field.path}: {error}");
                    }
                }
                if (item.isNew) {
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                else {
                    serialized.ApplyModifiedProperties();
                }
                EditorUtility.SetDirty(item.asset);
                AssetDatabase.SaveAssetIfDirty(item.asset);
            }
            Undo.CollapseUndoOperations(group);
        }

        /// <summary>The class named by 'type:', ignoring case, or null.</summary>
        public static Type FindType(string name) {
            foreach (var type in importableTypes) {
                if (string.Equals(type.Name, name, StringComparison.OrdinalIgnoreCase)) {
                    return type;
                }
            }
            return null;
        }

        static AssetFileImportItem Resolve(AssetFileEntry entry, string source, List<string> errors) {
            string where = $"{source}:{entry.line}";
            var type = FindType(entry.typeName);
            if (type == null) {
                var names = new List<string>();
                foreach (var t in importableTypes) {
                    names.Add(t.Name);
                }
                errors.Add($"{source}:{entry.typeLine}: asset files can't write '{entry.typeName}'. They write {string.Join(", ", names)}.");
                return null;
            }

            var existing = AssetDatabase.LoadMainAssetAtPath(entry.assetPath);
            if (existing != null) {
                if (existing.GetType() != type) {
                    errors.Add($"{where}: '{entry.assetPath}' is a {existing.GetType().Name}, not a {type.Name}.");
                    return null;
                }
                return new AssetFileImportItem { entry = entry, type = type, asset = (ScriptableObject)existing };
            }

            if (!entry.assetPath.StartsWith("Assets/") || !entry.assetPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) {
                errors.Add($"{where}: a new asset's path must start with 'Assets/' and end with '.asset'.");
                return null;
            }
            var folder = Path.GetDirectoryName(entry.assetPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder)) {
                errors.Add($"{where}: there's no folder '{folder}' for '{entry.assetPath}'. Create it first.");
                return null;
            }
            return new AssetFileImportItem { entry = entry, type = type, isNew = true };
        }

        // Writes every field into a scratch copy, in file order, so a list's size is set before its
        // elements, and records each one that changes. The copy is thrown away.
        static void DryRun(AssetFileImportItem item, string source, Dictionary<string, Type> newPath2type, List<string> errors) {
            var scratch = item.isNew ? ScriptableObject.CreateInstance(item.type) : Object.Instantiate(item.asset);
            scratch.hideFlags = HideFlags.HideAndDontSave;
            try {
                if (item.asset is ProgressKeySO oldKey) {
                    item.oldKeyId = oldKey.keyId;
                }
                var serialized = new SerializedObject(scratch);
                foreach (var field in item.entry.fields) {
                    string where = $"{source}:{field.line}";
                    if (field.path.StartsWith("m_")) {
                        errors.Add($"{where}: field '{field.path}' belongs to Unity, and asset files only set the asset's own fields.");
                        continue;
                    }
                    var property = FeatureEditApplier.FindProperty(serialized, field.path, out string pathError);
                    if (property == null) {
                        errors.Add($"{where}: {item.type.Name} {pathError}");
                        continue;
                    }

                    var tokens = Tokens(property, field.value);
                    var before = FeatureEditValues.Describe(property);
                    string error;
                    string after = NewAssetReference(property, tokens, newPath2type, out bool refersToNew, out error);
                    if (!refersToNew && error == null) {
                        after = FeatureEditValues.Normalize(property, tokens, out error);
                    }
                    if (error != null) {
                        errors.Add($"{where}: {item.type.Name}.{field.path}: {error}");
                        continue;
                    }
                    if (before == after) {
                        continue;
                    }
                    item.changes.Add($"{field.path}: {before} → {after}");
                    // An asset the file creates doesn't exist yet, so the scratch copy keeps its old value.
                    if (!refersToNew) {
                        error = FeatureEditValues.Write(property, tokens);
                        if (error != null) {
                            errors.Add($"{where}: {item.type.Name}.{field.path}: {error}");
                        }
                    }
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (scratch is ProgressKeySO newKey) {
                    item.newKeyId = newKey.keyId;
                }
            }
            finally {
                Object.DestroyImmediate(scratch);
            }
        }

        // A reference to an asset the file creates: its path, if the field can hold its class.
        static string NewAssetReference(SerializedProperty property, string[] tokens, Dictionary<string, Type> newPath2type, out bool refersToNew, out string error) {
            refersToNew = false;
            error = null;
            if (property.propertyType != SerializedPropertyType.ObjectReference || tokens.Length != 1) {
                return null;
            }
            var text = tokens[0].Replace('\\', '/');
            int hash = text.LastIndexOf('#');
            var path = hash >= 0 ? text.Substring(0, hash) : text;
            if (!newPath2type.TryGetValue(path, out var type)) {
                return null;
            }
            refersToNew = true;
            var holds = FeatureEditValues.ReferenceTypeName(property);
            if (hash >= 0) {
                error = $"'{path}' is created by this file, so it has nothing called '{text.Substring(hash + 1)}'.";
            }
            else if (!FeatureEditValues.Fits(type, holds)) {
                error = $"'{path}' is a {type.Name}, and this field holds a {holds}.";
            }
            return path;
        }

        // Each key's ID against every other key in the project, as it will be after importing, and a
        // warning when an existing key's ID changes, since progress is saved under it.
        static void CheckKeys(AssetFileImportPlan plan) {
            var keyItems = plan.items.FindAll(i => i.type == typeof(ProgressKeySO) && i.newKeyId != null);
            if (keyItems.Count == 0) {
                return;
            }
            var keys = ProgressKeyChecks.FindAllInProject();
            var standIns = new List<ProgressKeySO>();
            try {
                foreach (var item in keyItems) {
                    var standIn = ScriptableObject.CreateInstance<ProgressKeySO>();
                    standIn.hideFlags = HideFlags.HideAndDontSave;
                    standIn.name = Path.GetFileNameWithoutExtension(item.entry.assetPath);
                    var serialized = new SerializedObject(standIn);
                    serialized.FindProperty("id").stringValue = item.newKeyId;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    if (item.asset != null) {
                        keys.Remove((ProgressKeySO)item.asset);
                    }
                    keys.Add(standIn);
                    standIns.Add(standIn);
                }
                for (int i = 0; i < keyItems.Count; i++) {
                    var item = keyItems[i];
                    var idField = item.entry.fields.Find(f => f.path == "id");
                    int line = idField?.line ?? item.entry.line;
                    var problem = ProgressKeyChecks.FindProblem(standIns[i], keys);
                    if (problem != null) {
                        plan.errors.Add($"{plan.file.source}:{line}: progress key '{standIns[i].name}': {problem}");
                    }
                    else if (!item.isNew && !string.IsNullOrEmpty(item.oldKeyId) && !FeatureIds.comparer.Equals(item.oldKeyId, item.newKeyId)) {
                        plan.warnings.Add($"{standIns[i].name} changes its ID from '{item.oldKeyId}' to '{item.newKeyId}'. Progress saved under the old ID won't carry over.");
                    }
                }
            }
            finally {
                foreach (var standIn in standIns) {
                    Object.DestroyImmediate(standIn);
                }
            }
        }

        // Text, a path, a class, or an enum name is the whole value, without its quotes. Anything
        // else is numbers separated by spaces.
        static string[] Tokens(SerializedProperty property, string value) {
            switch (property.propertyType) {
                case SerializedPropertyType.String:
                case SerializedPropertyType.ObjectReference:
                case SerializedPropertyType.ManagedReference:
                case SerializedPropertyType.Enum:
                    bool quoted = value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"';
                    return new[] { quoted ? value.Substring(1, value.Length - 2) : value };
                default:
                    return value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            }
        }
    }
}

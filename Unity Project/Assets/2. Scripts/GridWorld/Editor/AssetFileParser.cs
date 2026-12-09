using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace GridWorld {
    /// <summary>
    /// Reads asset files. Every problem is added to the error list with its file and line, so one
    /// pass reports them all. Doesn't touch the asset database: paths and values stay text.
    /// </summary>
    /// <example>
    /// == Assets/8. Data/Elder.asset
    /// type: EntityDefinitionSO
    /// walkTicksPerTile: 20
    /// placeholderColor: 0.4 0.6 0.9 1
    /// speaker: Assets/8. Data/Speaker_Elder.asset
    /// </example>
    /// <remarks>
    /// A line starting with '#' is a comment. A value is the rest of the line, so a path or text can
    /// hold spaces without quotes. "Double quotes" around it keep spaces at its ends, or make it empty.
    /// </remarks>
    public static class AssetFileParser {
        public const string AssetStart = "==";
        public const string TypeKey = "type";

        static readonly Regex FieldPath = new Regex(@"^[A-Za-z_]\w*(\[\d+\])*(\.[A-Za-z_]\w*(\[\d+\])*)*$");

        public static AssetFile Parse(string text, string source, List<string> errors) {
            var file = new AssetFile { source = source };
            var lines = text.Replace("\r", "").Split('\n');
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AssetFileEntry entry = null;
            HashSet<string> fieldPaths = null;
            // Fields under a bad header would only repeat its error, and fields before the first
            // header are reported once.
            bool skipFields = false;

            for (int i = 0; i < lines.Length; i++) {
                int lineNumber = i + 1;
                var line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') {
                    continue;
                }
                string where = $"{source}:{lineNumber}";

                if (line.StartsWith(AssetStart)) {
                    var path = line.Substring(AssetStart.Length).Trim().Replace('\'', '/');
                    if (path.Length == 0) {
                        errors.Add($"{where}: '{AssetStart}' needs the asset's path, like '{AssetStart} Assets/8. Data/Elder.asset'.");
                        entry = null;
                        skipFields = true;
                        continue;
                    }
                    if (!paths.Add(path)) {
                        errors.Add($"{where}: '{path}' is already in the file. Combine them into one.");
                        entry = null;
                        skipFields = true;
                        continue;
                    }
                    entry = new AssetFileEntry { line = lineNumber, assetPath = path };
                    fieldPaths = new HashSet<string>(StringComparer.Ordinal);
                    file.assets.Add(entry);
                    continue;
                }

                int colon = line.IndexOf(':');
                if (colon <= 0) {
                    errors.Add($"{where}: expected 'field: value' or '{AssetStart} <asset path>'.");
                    continue;
                }
                if (entry == null) {
                    if (!skipFields) {
                        errors.Add($"{where}: a field comes before the first '{AssetStart} <asset path>'.");
                        skipFields = true;
                    }
                    continue;
                }
                var key = line.Substring(0, colon).Trim();
                var value = line.Substring(colon + 1).Trim();

                if (key == TypeKey) {
                    if (entry.typeName != null) {
                        errors.Add($"{where}: the asset's type is already set on line {entry.typeLine}.");
                    }
                    else if (value.Length == 0) {
                        errors.Add($"{where}: 'type:' needs a class name, like 'type: SpeakerSO'.");
                    }
                    else {
                        entry.typeName = value;
                        entry.typeLine = lineNumber;
                    }
                    continue;
                }
                if (!FieldPath.IsMatch(key)) {
                    errors.Add($"{where}: '{key}' isn't a field path. Use names, '.', and '[i]', like 'expressions[0].icon'.");
                    continue;
                }
                if (value.Length == 0) {
                    errors.Add($"{where}: '{key}' has no value. Write \"\" for empty text, or none for no asset.");
                    continue;
                }
                if (!fieldPaths.Add(key)) {
                    errors.Add($"{where}: '{key}' is already set earlier in this asset.");
                    continue;
                }
                entry.fields.Add(new AssetFileField { line = lineNumber, path = key, value = value });
            }

            foreach (var asset in file.assets) {
                if (asset.typeName == null) {
                    errors.Add($"{source}:{asset.line}: '{asset.assetPath}' needs a 'type:' line, like 'type: SpeakerSO'.");
                }
            }
            if (file.assets.Count == 0 && errors.Count == 0) {
                errors.Add($"{source}: there are no assets. Start one with '{AssetStart} <asset path>'.");
            }
            return file;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace GridWorld {
    /// <summary>
    /// What the <see cref="AuthoringWindow"/> shows: each world's areas with the spec and edit files
    /// whose headers name them, the dialogue and asset files, and the files that can't go under an area.
    /// </summary>
    public class AuthoringIndex {
        public List<AuthoringWorld> worlds = new List<AuthoringWorld>();
        public List<AuthoringFile> dialogue = new List<AuthoringFile>();
        public List<AuthoringFile> assets = new List<AuthoringFile>();
        /// <summary>Spec and edit files with no usable header, an unknown world, or an unknown area.</summary>
        public List<AuthoringFile> problems = new List<AuthoringFile>();

        /// <summary>
        /// Files the world's area list doesn't have go under a new area if they're specs, since Build
        /// creates it, and in <see cref="problems"/> if they're edit files. A file whose header is
        /// fine but whose body has errors still goes under its area, with its first error.
        /// </summary>
        public static AuthoringIndex Build(List<AuthoringWorld> worlds, IEnumerable<AuthoringFile> files) {
            var index = new AuthoringIndex { worlds = worlds };
            var path2world = new Dictionary<string, AuthoringWorld>();
            foreach (var world in worlds) {
                path2world[world.path] = world;
            }

            foreach (var file in files) {
                if (file.kind == AuthoringFileKind.Dialogue) {
                    index.dialogue.Add(file);
                    continue;
                }
                if (file.kind == AuthoringFileKind.Asset) {
                    index.assets.Add(file);
                    continue;
                }
                if (file.world == null || file.areaId == null) {
                    index.problems.Add(file);
                    continue;
                }
                if (!path2world.TryGetValue(file.world, out var world)) {
                    file.error = file.error ?? $"there's no world data at '{file.world}'.";
                    index.problems.Add(file);
                    continue;
                }

                var area = world.areas.Find(a => a.areaId == file.areaId);
                if (area == null && file.kind == AuthoringFileKind.Edit) {
                    file.error = file.error ?? $"world '{world.name}' has no area '{file.areaId}'.";
                    index.problems.Add(file);
                    continue;
                }
                if (area == null) {
                    area = new AuthoringArea { areaId = file.areaId };
                    world.areas.Add(area);
                }
                (file.kind == AuthoringFileKind.Spec ? area.specs : area.edits).Add(file);
            }

            Comparison<AuthoringFile> byName = (a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
            worlds.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            foreach (var world in worlds) {
                world.areas.Sort((a, b) => string.Compare(a.areaId, b.areaId, StringComparison.OrdinalIgnoreCase));
                foreach (var area in world.areas) {
                    area.specs.Sort(byName);
                    area.edits.Sort(byName);
                }
            }
            index.dialogue.Sort(byName);
            index.assets.Sort(byName);
            index.problems.Sort(byName);
            return index;
        }

        /// <summary>Reads a file's header with its parser, keeping the first error if there are any.</summary>
        public static AuthoringFile Read(AuthoringFileKind kind, string path, string text) {
            var file = new AuthoringFile { kind = kind, path = path, name = Path.GetFileName(path) };
            var errors = new List<string>();
            if (kind == AuthoringFileKind.Spec) {
                var spec = MapSpecParser.Parse(text, file.name, errors);
                file.world = spec?.world;
                file.areaId = spec?.id;
            }
            else if (kind == AuthoringFileKind.Edit) {
                var edits = FeatureEditParser.Parse(text, file.name, errors);
                file.world = edits?.world;
                file.areaId = edits?.areaId;
            }
            else if (kind == AuthoringFileKind.Dialogue) {
                var dialogues = DialogueFileParser.Parse(text, file.name, errors);
                file.dialogueCount = dialogues?.dialogues.Count ?? 0;
            }
            else {
                file.assetCount = AssetFileParser.Parse(text, file.name, errors).assets.Count;
            }
            if (errors.Count > 0) {
                file.error = errors.Count > 1 ? $"{errors[0]} (and {errors.Count - 1} more)" : errors[0];
            }
            return file;
        }

        /// <summary>Every <c>.txt</c> file in the four folders that exist, read with <see cref="Read"/>.</summary>
        public static List<AuthoringFile> ReadFolders(string specs, string edits, string dialogue, string assets) {
            var files = new List<AuthoringFile>();
            ReadFolder(files, AuthoringFileKind.Spec, specs);
            ReadFolder(files, AuthoringFileKind.Edit, edits);
            ReadFolder(files, AuthoringFileKind.Dialogue, dialogue);
            ReadFolder(files, AuthoringFileKind.Asset, assets);
            return files;
        }

        static void ReadFolder(List<AuthoringFile> files, AuthoringFileKind kind, string folder) {
            if (!Directory.Exists(folder)) {
                return;
            }
            foreach (var path in Directory.GetFiles(folder, "*.txt")) {
                try {
                    files.Add(Read(kind, path, File.ReadAllText(path)));
                }
                catch (IOException e) {
                    files.Add(new AuthoringFile { kind = kind, path = path, name = Path.GetFileName(path), error = e.Message });
                }
            }
        }
    }
}

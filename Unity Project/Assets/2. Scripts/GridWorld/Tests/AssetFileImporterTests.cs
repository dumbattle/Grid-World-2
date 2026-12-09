using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    public class AssetFileImporterTests {
        const string FolderName = "AssetFileImporterTestTemp";
        const string Folder = "Assets/" + FolderName;
        const string SpeakerPath = Folder + "/TEST_Speaker.asset";
        const string DefinitionPath = Folder + "/TEST_Definition.asset";
        const string KeyPath = Folder + "/TEST_Key.asset";
        const string IconsPath = Folder + "/TEST_Icons.asset";

        [SetUp]
        public void SetUp() {
            if (!AssetDatabase.IsValidFolder(Folder)) {
                AssetDatabase.CreateFolder("Assets", FolderName);
            }
        }

        [TearDown]
        public void TearDown() {
            AssetDatabase.DeleteAsset(Folder);
        }

        static AssetFileImportPlan Prepare(string text) {
            var errors = new List<string>();
            var file = AssetFileParser.Parse(text, "test.txt", errors);
            CollectionAssert.IsEmpty(errors, "The test's file should parse.");
            return AssetFileImporter.Prepare(file);
        }

        static void Import(string text) {
            var plan = Prepare(text);
            CollectionAssert.IsEmpty(plan.errors, "The test's file should import.");
            AssetFileImporter.Commit(plan);
        }

        // The speaker is listed after the definition that refers to it, so the reference only works
        // because every new asset is created before any field is set.
        const string SpeakerAndDefinition =
            "== " + DefinitionPath + "\n" +
            "type: EntityDefinitionSO\n" +
            "walkTicksPerTile: 20\n" +
            "placeholderColor: 0.25 0.5 0.75\n" +
            "speaker: " + SpeakerPath + "\n" +
            "\n" +
            "== " + SpeakerPath + "\n" +
            "type: SpeakerSO\n" +
            "displayName: \"Old Elder \"\n" +
            "expressions.size: 2\n" +
            "expressions[0].name: worried\n" +
            "expressions[1].name: happy\n";

        static string Key(string path, string id) {
            return $"== {path}\ntype: ProgressKeySO\nid: {id}\n";
        }

        [Test]
        public void Commit_NewAssets_CreatesThemWithTheirFields() {
            var plan = Prepare(SpeakerAndDefinition);
            CollectionAssert.IsEmpty(plan.errors);
            Assert.IsTrue(plan.items.TrueForAll(i => i.isNew));

            AssetFileImporter.Commit(plan);

            var speaker = AssetDatabase.LoadAssetAtPath<SpeakerSO>(SpeakerPath);
            var definition = AssetDatabase.LoadAssetAtPath<EntityDefinitionSO>(DefinitionPath);
            Assert.IsNotNull(speaker);
            Assert.IsNotNull(definition);
            Assert.AreEqual("Old Elder ", speaker.speakerName);
            Assert.AreEqual(2, new SerializedObject(speaker).FindProperty("expressions").arraySize);
            Assert.AreEqual(20, definition.walkTicks);
            Assert.AreEqual(8, definition.runTicks, "An unlisted field keeps its default.");
            Assert.AreEqual(new Color(0.25f, 0.5f, 0.75f, 1f), definition.placeholderTint);
            Assert.AreEqual(speaker, definition.dialogueSpeaker);
        }

        [Test]
        public void Prepare_SameFileAfterCommit_HasNoChanges() {
            Import(SpeakerAndDefinition);

            var plan = Prepare(SpeakerAndDefinition);

            CollectionAssert.IsEmpty(plan.errors);
            foreach (var item in plan.items) {
                Assert.IsFalse(item.isNew);
                CollectionAssert.IsEmpty(item.changes, item.entry.assetPath);
            }
        }

        [Test]
        public void Commit_ExistingAsset_ChangesOnlyListedFields() {
            Import(SpeakerAndDefinition);
            var definition = AssetDatabase.LoadAssetAtPath<EntityDefinitionSO>(DefinitionPath);
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("runTicksPerTile").intValue = 5;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var plan = Prepare($"== {DefinitionPath}\ntype: EntityDefinitionSO\nwalkTicksPerTile: 30\nspeaker: none\n");
            CollectionAssert.IsEmpty(plan.errors);
            CollectionAssert.AreEqual(new[] { "walkTicksPerTile: 20 → 30", $"speaker: {SpeakerPath} → none" }, plan.items[0].changes);
            AssetFileImporter.Commit(plan);

            Assert.AreEqual(30, definition.walkTicks);
            Assert.AreEqual(5, definition.runTicks);
            Assert.IsNull(definition.dialogueSpeaker);
        }

        [Test]
        public void Prepare_ListGrowsInFile_SetsTheNewElements() {
            Import($"== {SpeakerPath}\ntype: SpeakerSO\nexpressions.size: 1\nexpressions[0].name: worried\n");

            var plan = Prepare($"== {SpeakerPath}\ntype: SpeakerSO\nexpressions.size: 2\nexpressions[1].name: happy\n");

            CollectionAssert.IsEmpty(plan.errors);
            CollectionAssert.AreEqual(new[] { "expressions.size: 1 → 2", "expressions[1].name: worried → happy" }, plan.items[0].changes);
        }

        [Test]
        public void Prepare_SubAssetIcon_ResolvesByName() {
            CreateIcons(IconsPath, "TEST_Face", "TEST_Face_Worried");

            var plan = Prepare($"== {SpeakerPath}\ntype: SpeakerSO\ndefaultIcon: {IconsPath}#TEST_Face_Worried\n");
            CollectionAssert.IsEmpty(plan.errors);
            AssetFileImporter.Commit(plan);

            var speaker = AssetDatabase.LoadAssetAtPath<SpeakerSO>(SpeakerPath);
            Assert.AreEqual("TEST_Face_Worried", speaker.icon.name);
        }

        [Test]
        public void Prepare_PathHoldsAnotherType_Errors() {
            Import(Key(KeyPath, "TEST_asset_importer_key"));

            var plan = Prepare($"== {KeyPath}\ntype: SpeakerSO\n");

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("is a ProgressKeySO, not a SpeakerSO", plan.errors[0]);
        }

        [Test]
        public void Prepare_UnknownType_Errors() {
            var plan = Prepare($"== {KeyPath}\ntype: WorldDataSO\n");

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("can't write 'WorldDataSO'", plan.errors[0]);
        }

        [Test]
        public void Prepare_BadFields_ReportsEach() {
            var plan = Prepare($"== {DefinitionPath}\ntype: EntityDefinitionSO\nm_Name: x\nwalkSpeed: 3\nwalkTicksPerTile: fast\nplaceholderColor: 1 0\n");

            Assert.AreEqual(4, plan.errors.Count, string.Join("\n", plan.errors));
            StringAssert.Contains("belongs to Unity", plan.errors[0]);
            StringAssert.Contains("has no field 'walkSpeed'", plan.errors[1]);
            StringAssert.Contains("isn't a whole number", plan.errors[2]);
            StringAssert.Contains("colour", plan.errors[3]);
        }

        [Test]
        public void Prepare_ReferenceToNewAssetOfWrongType_Errors() {
            var plan = Prepare(Key(KeyPath, "TEST_asset_importer_key") + $"== {DefinitionPath}\ntype: EntityDefinitionSO\nspeaker: {KeyPath}\n");

            Assert.AreEqual(1, plan.errors.Count, string.Join("\n", plan.errors));
            StringAssert.Contains("is a ProgressKeySO, and this field holds a SpeakerSO", plan.errors[0]);
        }

        [Test]
        public void Prepare_MissingFolder_Errors() {
            var plan = Prepare(Key(Folder + "/Missing/TEST_Key.asset", "TEST_asset_importer_key"));

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("no folder", plan.errors[0]);
        }

        [Test]
        public void Prepare_KeysShareAnId_Errors() {
            var plan = Prepare(Key(KeyPath, "TEST_asset_importer_key") + Key(Folder + "/TEST_Key2.asset", "test_ASSET_importer_key"));

            Assert.AreEqual(2, plan.errors.Count, string.Join("\n", plan.errors));
            StringAssert.Contains("share a value", plan.errors[0]);
        }

        [Test]
        public void Prepare_KeyIdTakenByAnotherAsset_Errors() {
            Import(Key(KeyPath, "TEST_asset_importer_key"));

            var plan = Prepare(Key(Folder + "/TEST_Key2.asset", "TEST_asset_importer_key"));

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("'TEST_Key' also uses this ID", plan.errors[0]);
        }

        [Test]
        public void Prepare_BadKeyId_Errors() {
            var plan = Prepare(Key(KeyPath, "\"has spaces\""));

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("progress key 'TEST_Key'", plan.errors[0]);
        }

        [Test]
        public void Prepare_ExistingKeyIdChanges_Warns() {
            Import(Key(KeyPath, "TEST_asset_importer_key"));

            var plan = Prepare(Key(KeyPath, "TEST_asset_importer_renamed"));

            CollectionAssert.IsEmpty(plan.errors);
            Assert.AreEqual(1, plan.warnings.Count);
            StringAssert.Contains("from 'TEST_asset_importer_key' to 'TEST_asset_importer_renamed'", plan.warnings[0]);
        }

        [Test]
        public void Prepare_SameKeyAgain_HasNoErrorsOrWarnings() {
            Import(Key(KeyPath, "TEST_asset_importer_key"));

            var plan = Prepare(Key(KeyPath, "TEST_asset_importer_key"));

            CollectionAssert.IsEmpty(plan.errors, "A key doesn't clash with its own old ID.");
            CollectionAssert.IsEmpty(plan.warnings);
            CollectionAssert.IsEmpty(plan.items[0].changes);
        }

        /// <summary>
        /// Maps/assets/TEST_assets.txt is exported by 'mapread.py assets' from the test assets, so this
        /// catches the exporter and the importer disagreeing about the format.
        /// </summary>
        [Test]
        public void CommittedTestAssets_MatchTheirAssets() {
            var path = Path.Combine(MapPaths.assets, "TEST_assets.txt");
            if (!File.Exists(path)) {
                Assert.Ignore($"No file at {path}.");
            }
            var errors = new List<string>();
            var file = AssetFileParser.Parse(File.ReadAllText(path), "TEST_assets.txt", errors);
            CollectionAssert.IsEmpty(errors);

            var plan = AssetFileImporter.Prepare(file);

            CollectionAssert.IsEmpty(plan.errors);
            CollectionAssert.IsEmpty(plan.warnings);
            Assert.IsNotEmpty(plan.items);
            foreach (var item in plan.items) {
                Assert.IsFalse(item.isNew, $"{item.entry.assetPath} doesn't exist.");
                CollectionAssert.IsEmpty(item.changes, item.entry.assetPath);
            }
        }

        /// <summary>An asset holding a texture and one sprite per name, like a sprite sheet.</summary>
        internal static void CreateIcons(string path, params string[] spriteNames) {
            var holder = ScriptableObject.CreateInstance<EntityDefinitionSO>();
            AssetDatabase.CreateAsset(holder, path);
            var texture = new Texture2D(4, 4) { name = "TEST_IconTexture" };
            AssetDatabase.AddObjectToAsset(texture, holder);
            foreach (var name in spriteNames) {
                var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
                sprite.name = name;
                AssetDatabase.AddObjectToAsset(sprite, holder);
            }
            AssetDatabase.SaveAssets();
        }
    }
}

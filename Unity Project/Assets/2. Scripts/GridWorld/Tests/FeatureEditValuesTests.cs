using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    public class FeatureEditValuesTests {
        const string FolderName = "FeatureEditValuesTestTemp";
        const string Folder = "Assets/" + FolderName;
        const string SheetPath = Folder + "/TEST_Sheet.asset";
        const string SinglePath = Folder + "/TEST_Single.asset";

        [SetUp]
        public void SetUp() {
            if (!AssetDatabase.IsValidFolder(Folder)) {
                AssetDatabase.CreateFolder("Assets", FolderName);
            }
            AssetFileImporterTests.CreateIcons(SheetPath, "TEST_A", "TEST_B");
            AssetFileImporterTests.CreateIcons(SinglePath, "TEST_Only");
        }

        [TearDown]
        public void TearDown() {
            AssetDatabase.DeleteAsset(Folder);
        }

        static SerializedProperty Property(ScriptableObject asset, string path) {
            return new SerializedObject(asset).FindProperty(path);
        }

        [Test]
        public void Normalize_ColorWithoutAlpha_IsOpaque() {
            var definition = ScriptableObject.CreateInstance<EntityDefinitionSO>();
            var property = Property(definition, "placeholderColor");

            var text = FeatureEditValues.Normalize(property, new[] { "0.5", "0.25", "1" }, out string error);

            Assert.IsNull(error);
            Assert.AreEqual("0.5 0.25 1 1", text);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Write_Color_DescribesTheSame() {
            var definition = ScriptableObject.CreateInstance<EntityDefinitionSO>();
            var property = Property(definition, "placeholderColor");

            Assert.IsNull(FeatureEditValues.Write(property, new[] { "0.1", "0.2", "0.3", "0.4" }));

            Assert.AreEqual(new Color(0.1f, 0.2f, 0.3f, 0.4f), property.colorValue);
            Assert.AreEqual("0.1 0.2 0.3 0.4", FeatureEditValues.Describe(property));
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void Write_SubAssetByName_DescribesItWithItsName() {
            var speaker = ScriptableObject.CreateInstance<SpeakerSO>();
            var property = Property(speaker, "defaultIcon");

            Assert.IsNull(FeatureEditValues.Write(property, new[] { SheetPath + "#TEST_B" }));

            Assert.AreEqual("TEST_B", property.objectReferenceValue.name);
            Assert.AreEqual(SheetPath + "#TEST_B", FeatureEditValues.Describe(property));
            Object.DestroyImmediate(speaker);
        }

        [Test]
        public void Normalize_PathWithOneFittingSubAsset_FindsIt() {
            var speaker = ScriptableObject.CreateInstance<SpeakerSO>();
            var property = Property(speaker, "defaultIcon");

            var text = FeatureEditValues.Normalize(property, new[] { SinglePath }, out string error);

            Assert.IsNull(error);
            Assert.AreEqual(SinglePath + "#TEST_Only", text);
            Object.DestroyImmediate(speaker);
        }

        [Test]
        public void Normalize_PathWithSeveralFittingSubAssets_AsksForAName() {
            var speaker = ScriptableObject.CreateInstance<SpeakerSO>();
            var property = Property(speaker, "defaultIcon");

            Assert.IsNull(FeatureEditValues.Normalize(property, new[] { SheetPath }, out string error));

            StringAssert.Contains("has 2 objects of type Sprite", error);
            Object.DestroyImmediate(speaker);
        }

        [Test]
        public void Normalize_UnknownSubAsset_Errors() {
            var speaker = ScriptableObject.CreateInstance<SpeakerSO>();
            var property = Property(speaker, "defaultIcon");

            Assert.IsNull(FeatureEditValues.Normalize(property, new[] { SheetPath + "#TEST_C" }, out string error));

            StringAssert.Contains("has no Sprite called 'TEST_C'", error);
            Object.DestroyImmediate(speaker);
        }

        [Test]
        public void Normalize_AssetOfWrongType_Errors() {
            var definition = ScriptableObject.CreateInstance<EntityDefinitionSO>();
            var property = Property(definition, "speaker");

            Assert.IsNull(FeatureEditValues.Normalize(property, new[] { SinglePath }, out string error));

            StringAssert.Contains("is a EntityDefinitionSO, and this field holds a SpeakerSO", error);
            Object.DestroyImmediate(definition);
        }
    }
}

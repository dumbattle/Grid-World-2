using System.Collections.Generic;
using NUnit.Framework;

namespace GridWorld.Tests {
    public class AssetFileParserTests {
        const string Sample =
            "# A comment\n" +
            "== Assets/8. Data/Speaker Elder.asset\n" +
            "type: SpeakerSO\n" +
            "displayName: Old Elder\n" +
            "expressions.size: 1\n" +
            "expressions[0].icon: Assets/Faces.png#Elder_Worried\n" +
            "\n" +
            "==Assets/8. Data/Key.asset\n" +
            "type: ProgressKeySO\n" +
            "id: \"\"\n";

        static AssetFile Parse(string text, List<string> errors) {
            return AssetFileParser.Parse(text, "test.txt", errors);
        }

        [Test]
        public void Parse_Sample_ReadsAssetsAndFields() {
            var errors = new List<string>();

            var file = Parse(Sample, errors);

            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(2, file.assets.Count);
            var speaker = file.assets[0];
            Assert.AreEqual("Assets/8. Data/Speaker Elder.asset", speaker.assetPath);
            Assert.AreEqual(2, speaker.line);
            Assert.AreEqual("SpeakerSO", speaker.typeName);
            Assert.AreEqual(3, speaker.fields.Count);
            Assert.AreEqual("displayName", speaker.fields[0].path);
            Assert.AreEqual("Old Elder", speaker.fields[0].value);
            Assert.AreEqual(4, speaker.fields[0].line);
            Assert.AreEqual("expressions[0].icon", speaker.fields[2].path);
            Assert.AreEqual("Assets/Faces.png#Elder_Worried", speaker.fields[2].value);

            var key = file.assets[1];
            Assert.AreEqual("Assets/8. Data/Key.asset", key.assetPath);
            Assert.AreEqual("\"\"", key.fields[0].value, "Quotes are left for the importer, which knows the field's type.");
        }

        [Test]
        public void Parse_FieldBeforeHeader_ErrorsOnce() {
            var errors = new List<string>();

            Parse("type: SpeakerSO\ndisplayName: x\n== Assets/A.asset\ntype: SpeakerSO\n", errors);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("test.txt:1", errors[0]);
            StringAssert.Contains("before the first", errors[0]);
        }

        [Test]
        public void Parse_MissingType_Errors() {
            var errors = new List<string>();

            Parse("== Assets/A.asset\ndisplayName: x\n", errors);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("needs a 'type:' line", errors[0]);
        }

        [Test]
        public void Parse_FieldSetTwice_Errors() {
            var errors = new List<string>();

            Parse("== Assets/A.asset\ntype: SpeakerSO\ndisplayName: x\ndisplayName: y\n", errors);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("test.txt:4", errors[0]);
            StringAssert.Contains("already set", errors[0]);
        }

        [Test]
        public void Parse_AssetTwice_Errors() {
            var errors = new List<string>();

            Parse("== Assets/A.asset\ntype: SpeakerSO\n== assets/a.asset\ntype: SpeakerSO\ndisplayName: x\n", errors);

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("already in the file", errors[0]);
        }

        [Test]
        public void Parse_BadLines_ReportsEach() {
            var errors = new List<string>();

            Parse("== Assets/A.asset\ntype: SpeakerSO\nno colon here\nbad path!: 1\nempty:\n", errors);

            Assert.AreEqual(3, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("test.txt:3", errors[0]);
            StringAssert.Contains("isn't a field path", errors[1]);
            StringAssert.Contains("has no value", errors[2]);
        }

        [Test]
        public void Parse_NoAssets_Errors() {
            var errors = new List<string>();

            Parse("# Only a comment\n", errors);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("no assets", errors[0]);
        }
    }
}

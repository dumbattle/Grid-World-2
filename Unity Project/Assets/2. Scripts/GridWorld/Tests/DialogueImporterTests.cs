using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GridWorld.Tests {
    public class DialogueImporterTests {
        const string FolderName = "DialogueImporterTestTemp";
        const string Folder = "Assets/" + FolderName;
        const string SpeakerName = "TEST_ImporterSpeaker";
        const string DialoguePath = Folder + "/TEST_Dialogue.asset";


        [SetUp]
        public void SetUp() {
            if (!AssetDatabase.IsValidFolder(Folder)) {
                AssetDatabase.CreateFolder("Assets", FolderName);
            }
            CreateSpeaker($"{Folder}/{SpeakerName}.asset");
        }

        [TearDown]
        public void TearDown() {
            AssetDatabase.DeleteAsset(Folder);
        }

        static SpeakerSO CreateSpeaker(string path) {
            var speaker = ScriptableObject.CreateInstance<SpeakerSO>();
            AssetDatabase.CreateAsset(speaker, path);
            return speaker;
        }

        static DialogueImportPlan Prepare(string text) {
            var errors = new List<string>();
            var file = DialogueFileParser.Parse(text, "test.txt", errors);
            CollectionAssert.IsEmpty(errors, "The test's file should parse.");
            return DialogueImporter.Prepare(file);
        }

        static string Text(string body) {
            return $"== {DialoguePath}\nspeaker: {SpeakerName}\nposition: top\n\n{body}";
        }

        const string TwoPages = "First page.\n---\n[expression: happy, name: Someone, hide icon]\nSecond page.\nchoices: Yes | No\ncancel: No\n";

        [Test]
        public void Commit_NewDialogue_CreatesTheAsset() {
            var plan = Prepare(Text(TwoPages));
            CollectionAssert.IsEmpty(plan.errors);
            Assert.IsTrue(plan.items[0].isNew);

            DialogueImporter.Commit(plan);

            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueSO>(DialoguePath);
            Assert.IsNotNull(dialogue);
            Assert.AreEqual(SpeakerName, dialogue.speakerOverride.name);
            Assert.AreEqual(DialogueBoxPosition.Top, dialogue.boxPosition);
            Assert.AreEqual(2, dialogue.pageCount);
            Assert.AreEqual("First page.", dialogue.GetPage(0).pageText);
            var second = dialogue.GetPage(1);
            Assert.AreEqual("Second page.", second.pageText);
            Assert.AreEqual("happy", second.pageExpression);
            Assert.AreEqual("Someone", second.pageName);
            Assert.IsTrue(second.isIconHidden);
            Assert.IsFalse(second.isNameHidden);
            Assert.AreEqual(2, dialogue.choiceCount);
            Assert.AreEqual("No", dialogue.GetChoice(1));
            Assert.AreEqual(1, dialogue.cancelChoiceIndex);
        }

        [Test]
        public void Prepare_SameFileAfterCommit_HasNoChanges() {
            DialogueImporter.Commit(Prepare(Text(TwoPages)));

            var plan = Prepare(Text(TwoPages));

            CollectionAssert.IsEmpty(plan.errors);
            Assert.IsFalse(plan.items[0].isNew);
            CollectionAssert.IsEmpty(plan.items[0].changes);
        }

        [Test]
        public void Commit_ChangedFile_ListsAndWritesTheChanges() {
            DialogueImporter.Commit(Prepare(Text(TwoPages)));

            var plan = Prepare(Text("First page, changed.\n---\n[expression: happy]\nSecond page.\n---\nA new page.\n"));
            var changes = plan.items[0].changes;

            CollectionAssert.AreEqual(new[] {
                "page 1 text: \"First page.\" → \"First page, changed.\"",
                "page 2 name: \"Someone\" → \"\"",
                "page 2 hide icon: yes → no",
                "page 3 added: \"A new page.\"",
                "choices: Yes | No → none",
                "cancel: No → none",
            }, changes);

            DialogueImporter.Commit(plan);
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueSO>(DialoguePath);
            Assert.AreEqual(3, dialogue.pageCount);
            Assert.AreEqual("First page, changed.", dialogue.GetPage(0).pageText);
            Assert.AreEqual(0, dialogue.choiceCount);
            Assert.AreEqual(-1, dialogue.cancelChoiceIndex);
        }

        [Test]
        public void Describe_FewerPages_ListsRemovedPages() {
            var before = new DialogueContent();
            before.pages.Add(new DialoguePageContent { text = "One." });
            before.pages.Add(new DialoguePageContent { text = "Two.\nStill two." });
            var after = new DialogueContent { position = DialogueBoxPosition.Top };
            after.pages.Add(new DialoguePageContent { text = "One." });

            var changes = DialogueChanges.Describe(before, after);

            CollectionAssert.AreEqual(new[] { "position: bottom → top", "page 2 removed: \"Two.⏎Still two.\"" }, changes);
        }

        [Test]
        public void Prepare_SpeakerByPath_Resolves() {
            var plan = Prepare($"== {DialoguePath}\n[speaker: {Folder}/{SpeakerName}.asset]\nHi.\n");

            CollectionAssert.IsEmpty(plan.errors);
            Assert.AreEqual(SpeakerName, plan.items[0].content.pages[0].speaker.name);
        }

        [Test]
        public void Prepare_SpeakerNameUsedTwice_Errors() {
            AssetDatabase.CreateFolder(Folder, "Other");
            CreateSpeaker($"{Folder}/Other/{SpeakerName}.asset");

            var plan = Prepare($"== {DialoguePath}\nspeaker: {SpeakerName}\n\nHi.\n");

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("more than one speaker", plan.errors[0]);
        }

        [TestCase("speaker: TEST_NoSuchSpeaker\n\nHi.\n", "no speaker called")]
        [TestCase("[speaker: Assets/Nowhere/Speaker.asset]\nHi.\n", "no speaker at")]
        [TestCase("[icon: Assets/Nowhere/Face.png]\nHi.\n", "no sprite at")]
        public void Prepare_BadReference_Errors(string body, string expected) {
            var plan = Prepare($"== {DialoguePath}\n{body}");

            Assert.AreEqual(1, plan.errors.Count, string.Join("\n", plan.errors));
            StringAssert.Contains(expected, plan.errors[0]);
            StringAssert.StartsWith("test.txt:", plan.errors[0]);
        }

        [Test]
        public void Prepare_PathHoldsAnotherAsset_Errors() {
            var plan = Prepare($"== {Folder}/{SpeakerName}.asset\nHi.\n");

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("not a dialogue", plan.errors[0]);
        }

        [Test]
        public void Prepare_MissingFolder_Errors() {
            var plan = Prepare($"== {Folder}/Missing/TEST_Dialogue.asset\nHi.\n");

            Assert.AreEqual(1, plan.errors.Count);
            StringAssert.Contains("no folder", plan.errors[0]);
        }

        /// <summary>
        /// Maps/dialogue/TEST_dialogue.txt is exported by 'mapread.py dialogue' from the test dialogues,
        /// so this catches the exporter and the importer disagreeing about the format.
        /// </summary>
        [Test]
        public void CommittedTestDialogues_MatchTheirAssets() {
            var path = Path.Combine(MapPaths.dialogue, "TEST_dialogue.txt");
            if (!File.Exists(path)) {
                Assert.Ignore($"No file at {path}.");
            }
            var errors = new List<string>();
            var file = DialogueFileParser.Parse(File.ReadAllText(path), "TEST_dialogue.txt", errors);
            CollectionAssert.IsEmpty(errors);

            var plan = DialogueImporter.Prepare(file);

            CollectionAssert.IsEmpty(plan.errors);
            Assert.IsNotEmpty(plan.items);
            foreach (var item in plan.items) {
                Assert.IsFalse(item.isNew, $"{item.entry.assetPath} doesn't exist.");
                CollectionAssert.IsEmpty(item.changes, item.entry.assetPath);
            }
        }
    }
}

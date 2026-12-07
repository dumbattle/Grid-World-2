using System.Collections.Generic;
using NUnit.Framework;

namespace GridWorld.Tests {
    public class DialogueFileParserTests {
        const string Sample =
            "# A comment\n" +
            "== Assets/Data/Talker.asset\n" +
            "speaker: Villager\n" +
            "position: top\n" +
            "\n" +
            "Hello! Nice day for it.\n" +
            "Second line.\n" +
            "---\n" +
            "[expression: happy, name: \"Mr. Big, Jr.\", hide icon]\n" +
            "The meadow's just north.\n" +
            "---\n" +
            "[speaker: Guard, icon: Assets/Art/Faces.png#Guard_1, hide name]\n" +
            "Move along.\n" +
            "choices: Yes | No\n" +
            "cancel: no\n" +
            "\n" +
            "== Assets/Data/Sign.asset\n" +
            "A sign.\n";

        static DialogueFile Parse(string text, List<string> errors) {
            return DialogueFileParser.Parse(text, "test.txt", errors);
        }

        [Test]
        public void Parse_Sample_ReadsEveryPart() {
            var errors = new List<string>();
            var file = Parse(Sample, errors);

            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(2, file.dialogues.Count);
            var talker = file.dialogues[0];
            Assert.AreEqual("Assets/Data/Talker.asset", talker.assetPath);
            Assert.AreEqual(2, talker.line);
            Assert.AreEqual("Villager", talker.speaker);
            Assert.AreEqual(DialogueBoxPosition.Top, talker.position);
            Assert.AreEqual(3, talker.pages.Count);
            Assert.AreEqual("Hello! Nice day for it.\nSecond line.", talker.pages[0].text);

            var second = talker.pages[1];
            Assert.AreEqual("The meadow's just north.", second.text);
            Assert.AreEqual("happy", second.expression);
            Assert.AreEqual("Mr. Big, Jr.", second.name);
            Assert.IsTrue(second.hideIcon);
            Assert.IsFalse(second.hideName);
            Assert.IsNull(second.speaker);

            var third = talker.pages[2];
            Assert.AreEqual("Guard", third.speaker);
            Assert.AreEqual("Assets/Art/Faces.png#Guard_1", third.icon);
            Assert.IsTrue(third.hideName);
            CollectionAssert.AreEqual(new[] { "Yes", "No" }, talker.choices);
            Assert.AreEqual(1, talker.cancelChoice);

            var sign = file.dialogues[1];
            Assert.IsNull(sign.speaker);
            Assert.AreEqual(DialogueBoxPosition.Bottom, sign.position);
            Assert.AreEqual(1, sign.pages.Count);
            Assert.AreEqual("A sign.", sign.pages[0].text);
            CollectionAssert.IsEmpty(sign.choices);
            Assert.AreEqual(-1, sign.cancelChoice);
        }

        [Test]
        public void Parse_EscapedLines_AreText() {
            var errors = new List<string>();
            var file = Parse(
                "== Assets/A.asset\n" +
                "\\Note: this isn't a header.\n" +
                "\\---\n" +
                "\\# not a comment\n" +
                "\\choices: not choices\n" +
                "---\n" +
                "\\[not settings]\n" +
                "  indented\n", errors);

            CollectionAssert.IsEmpty(errors);
            var pages = file.dialogues[0].pages;
            Assert.AreEqual(2, pages.Count);
            Assert.AreEqual("Note: this isn't a header.\n---\n# not a comment\nchoices: not choices", pages[0].text);
            Assert.AreEqual("[not settings]\n  indented", pages[1].text);
        }

        [Test]
        public void Parse_BlankLinesInsideAPage_AreKept() {
            var errors = new List<string>();
            var file = Parse("== Assets/A.asset\n\n\nOne.\n\nTwo.\n\n---\nThree.\n", errors);

            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual("One.\n\nTwo.", file.dialogues[0].pages[0].text);
            Assert.AreEqual("Three.", file.dialogues[0].pages[1].text);
        }

        [Test]
        public void Parse_NoneValues_AreNull() {
            var errors = new List<string>();
            var file = Parse("== Assets/A.asset\nspeaker: none\n\n[speaker: none, icon: none]\nHi.\nchoices: A | B\ncancel: none\n", errors);

            CollectionAssert.IsEmpty(errors);
            var dialogue = file.dialogues[0];
            Assert.IsNull(dialogue.speaker);
            Assert.IsNull(dialogue.pages[0].speaker);
            Assert.IsNull(dialogue.pages[0].icon);
            Assert.AreEqual(-1, dialogue.cancelChoice);
        }

        [TestCase("Hi.\n", "before the first")]
        [TestCase("== Data/A.asset\nHi.\n", "isn't an asset path")]
        [TestCase("== Assets/A.txt\nHi.\n", "isn't an asset path")]
        [TestCase("== Assets/A.asset\nHi.\n== Assets/a.asset\nHi.\n", "already has a dialogue")]
        [TestCase("== Assets/A.asset\n", "has no pages")]
        [TestCase("== Assets/A.asset\nspeaker: X\n", "has no pages")]
        [TestCase("== Assets/A.asset\nmood: grumpy\n\nHi.\n", "unknown header 'mood:'")]
        [TestCase("== Assets/A.asset\nposition: middle\n\nHi.\n", "isn't 'bottom' or 'top'")]
        [TestCase("== Assets/A.asset\nHi.\n---\n---\nThere.\n", "no text")]
        [TestCase("== Assets/A.asset\nHi.\n---\n", "no text")]
        [TestCase("== Assets/A.asset\n[hide name]\n", "no text")]
        [TestCase("== Assets/A.asset\n[mood: grumpy]\nHi.\n", "unknown page setting")]
        [TestCase("== Assets/A.asset\n[hide face]\nHi.\n", "isn't a page setting")]
        [TestCase("== Assets/A.asset\n[name: A, name: B]\nHi.\n", "set twice")]
        [TestCase("== Assets/A.asset\n[name: A\nHi.\n", "must end with ']'")]
        [TestCase("== Assets/A.asset\n[name: A, ]\nHi.\n", "empty item")]
        [TestCase("== Assets/A.asset\nHi.\nchoices: A | | B\n", "choice is empty")]
        [TestCase("== Assets/A.asset\nHi.\ncancel: A\n", "goes after a 'choices:'")]
        [TestCase("== Assets/A.asset\nHi.\nchoices: A | B\ncancel: C\n", "isn't one of the choices")]
        [TestCase("== Assets/A.asset\nHi.\nchoices: A | a\ncancel: A\n", "more than one choice")]
        [TestCase("== Assets/A.asset\nHi.\nchoices: A | B\ncancel: A\ncancel: B\n", "already has a 'cancel:'")]
        [TestCase("== Assets/A.asset\nHi.\nchoices: A | B\n---\nMore.\n", "only 'cancel:' can follow")]
        public void Parse_BadFile_ReportsIt(string text, string expected) {
            var errors = new List<string>();
            Parse(text, errors);

            Assert.IsTrue(errors.Exists(e => e.Contains(expected)), $"Expected an error containing \"{expected}\", got:\n{string.Join("\n", errors)}");
            Assert.IsTrue(errors.TrueForAll(e => e.StartsWith("test.txt:")), string.Join("\n", errors));
        }
    }
}

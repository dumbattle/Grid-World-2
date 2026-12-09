using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class TalkVariantTests {
        class AdvanceContext : WorldFunctionContext, IPerm_AdvanceProgress { }

        TestWorld test;
        TestAssets assets;
        GameObject gridObject;
        ProgressKeySO metElder;
        ProgressKeySO battlesWon;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            assets = new TestAssets();
            gridObject = new GameObject("Grid", typeof(Grid));
            metElder = assets.ProgressKey("met_elder");
            battlesWon = assets.ProgressKey("battles_won");
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.Object.DestroyImmediate(gridObject);
            assets.Dispose();
            test.Dispose();
        }

        DialogueSO Dialogue(string name, params string[] pages) {
            var dialogue = assets.Create<DialogueSO>();
            dialogue.name = name;
            var properties = new SerializedObject(dialogue);
            var array = properties.FindProperty("pages");
            array.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++) {
                array.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue = pages[i];
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        void Advance(ProgressKeySO key) {
            test.world.GetContext<AdvanceContext>().AdvanceProgress(key, 1);
        }

        DialogueSO Posted() {
            return test.world.GetContext<DialogueUIContext>().TryGetDialogue(out var request) ? request.dialogue : null;
        }

        // An NPC at (0,1) facing the player, with the given fallback and variants.
        EntityID SpawnTalker(DialogueSO fallback, params TalkVariant[] variants) {
            test.SpawnPlayer(Vector2Int.zero, Direction4.up);
            var npc = test.Spawn(new Vector2Int(0, 1), Direction4.up);
            test.world.GetContext<FeatureLoadContext>().AddDialogue(npc, fallback);
            test.AddEntityInteraction(npc, new TalkCutscene(npc, variants));
            return npc;
        }

        DialogueSO Talk(EntityID npc) {
            test.world.interactions.entities.TryGet(npc, out var cutscene);
            test.RequestCutscene(cutscene);
            test.Tick();
            var said = Posted();
            test.world.GetContext<DialogueUIContext>().FinishDialogue();
            test.Tick();
            return said;
        }

        // --- Choosing ---

        [Test]
        public void TalkCutscene_NoVariants_SaysTheFallback() {
            var fallback = Dialogue("fallback", "hello");
            var npc = SpawnTalker(fallback);

            Assert.AreSame(fallback, Talk(npc));
        }

        [Test]
        public void TalkCutscene_VariantDoesNotHold_SaysTheFallback() {
            var fallback = Dialogue("fallback", "hello");
            var npc = SpawnTalker(fallback, new TalkVariant(new ProgressAtLeast(metElder), Dialogue("met", "you met the elder")));

            Assert.AreSame(fallback, Talk(npc));
        }

        [Test]
        public void TalkCutscene_SeveralVariantsHold_SaysTheFirst() {
            var first = Dialogue("first", "one");
            var npc = SpawnTalker(Dialogue("fallback", "hello"),
                new TalkVariant(new ProgressAtLeast(battlesWon), Dialogue("battles", "zero")),
                new TalkVariant(new ProgressAtLeast(metElder), first),
                new TalkVariant(new ProgressNot(new ProgressAtLeast(battlesWon)), Dialogue("second", "two")));
            Advance(metElder);

            Assert.AreSame(first, Talk(npc));
        }

        [Test]
        public void TalkCutscene_ProgressAdvancesBetweenTalks_SaysTheVariantNextTime() {
            var fallback = Dialogue("fallback", "hello");
            var met = Dialogue("met", "you met the elder");
            var npc = SpawnTalker(fallback, new TalkVariant(new ProgressAtLeast(metElder), met));

            Assert.AreSame(fallback, Talk(npc));
            Advance(metElder);
            Assert.AreSame(met, Talk(npc));
        }

        // --- Load ---

        WorldInstance Load(NpcTalkData talk) {
            var record = new NpcData(test.definition, new Vector2Int(1, 1), Direction4.Enum.down, new List<NpcAddonData> { talk });
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll, record);
            var world = new WorldInstance();
            var catalogue = new WorldFeatureCatalogue();
            catalogue.Register(new NpcFeatureType());
            TestWorld.LoadWorld(world, new[] { area }, catalogue);
            return world;
        }

        static IEnumerable<TestCaseData> BadVariants() {
            yield return new TestCaseData(null, true, "It's empty").SetName("Load_EmptyVariant_ThrowsNamingTheVariant");
            yield return new TestCaseData(new ProgressAtLeast(null), true, "no progress key").SetName("Load_VariantWithBadCondition_ThrowsNamingTheVariant");
            yield return new TestCaseData(null, false, "no condition").SetName("Load_VariantWithNoCondition_ThrowsNamingTheVariant");
        }

        [TestCaseSource(nameof(BadVariants))]
        public void Load_BadVariant_ThrowsNamingTheVariant(ProgressCondition condition, bool nullVariant, string message) {
            var good = new TalkVariant(new ProgressAtLeast(metElder), Dialogue("met", "hi"));
            var bad = nullVariant && condition == null ? null : new TalkVariant(condition, Dialogue("bad", "hi"));
            var talk = new NpcTalkData(Dialogue("fallback", "hello"), good, bad);

            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(talk);
            });
            StringAssert.Contains("'meadow'", error.Message);
            StringAssert.Contains("talk variant 2", error.Message);
            StringAssert.Contains(message, error.Message);
        }

        [Test]
        public void Load_VariantWithNoDialogue_Throws() {
            var talk = new NpcTalkData(Dialogue("fallback", "hello"), new TalkVariant(new ProgressAtLeast(metElder), null));

            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(talk);
            });
            StringAssert.Contains("talk variant 1. It has no dialogue", error.Message);
        }

        [Test]
        public void Load_VariantDialogueWithNoPages_Throws() {
            var talk = new NpcTalkData(Dialogue("fallback", "hello"), new TalkVariant(new ProgressAtLeast(metElder), Dialogue("empty")));

            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(talk);
            });
            StringAssert.Contains("dialogue 'empty' has no pages", error.Message);
        }

        [Test]
        public void Load_GoodVariantThatDoesNotHoldYet_Loads() {
            var talk = new NpcTalkData(Dialogue("fallback", "hello"), new TalkVariant(new ProgressAtLeast(metElder, 3), Dialogue("met", "hi")));

            var world = Load(talk);

            var id = world.occupancy.Get(new Vector2Int(1, 1));
            Assert.IsInstanceOf<TalkCutscene>(world.interactions.entities.Get(id));
        }

        // --- Bake ---

        SerializedObject TalkBehaviour(DialogueSO fallback, params (ProgressCondition when, DialogueSO dialogue)[] variants) {
            var npcObject = new GameObject("Npc");
            npcObject.transform.SetParent(gridObject.transform, false);
            npcObject.transform.position = new Vector3(0.5f, 0.5f);
            var npc = new SerializedObject(npcObject.AddComponent<NpcBehaviour>());
            npc.FindProperty("definition").objectReferenceValue = test.definition;
            npc.ApplyModifiedPropertiesWithoutUndo();

            var talk = new SerializedObject(npcObject.AddComponent<NpcTalkBehaviour>());
            talk.FindProperty("dialogue").objectReferenceValue = fallback;
            var array = talk.FindProperty("variants");
            array.arraySize = variants.Length;
            for (int i = 0; i < variants.Length; i++) {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("when").managedReferenceValue = variants[i].when;
                element.FindPropertyRelative("dialogue").objectReferenceValue = variants[i].dialogue;
            }
            talk.ApplyModifiedPropertiesWithoutUndo();
            return talk;
        }

        List<WorldFeatureData> Bake() {
            var records = new List<WorldFeatureData>();
            var baker = new WorldFeatureBaker("meadow", gridObject.GetComponent<Grid>(), records);
            foreach (var feature in gridObject.GetComponentsInChildren<WorldFeatureBehaviour>()) {
                feature.Bake(baker);
            }
            return records;
        }

        static NpcTalkData TalkOf(WorldFeatureData record) {
            foreach (var addon in ((NpcData)record).addons) {
                if (addon is NpcTalkData talk) {
                    return talk;
                }
            }
            return null;
        }

        [Test]
        public void Bake_Variants_CopiesThemInOrderWithTheirOwnConditions() {
            var met = Dialogue("met", "hi");
            var won = Dialogue("won", "hi");
            var talk = TalkBehaviour(Dialogue("fallback", "hello"), (new ProgressAtLeast(metElder), met), (new ProgressAtLeast(battlesWon, 2), won));

            var baked = TalkOf(Bake()[0]).talkVariants;

            Assert.AreEqual(2, baked.Count);
            Assert.AreSame(met, baked[0].variantDialogue);
            Assert.AreSame(won, baked[1].variantDialogue);
            Assert.AreEqual(2, ((ProgressAtLeast)baked[1].condition).value);
            Assert.AreNotSame(talk.FindProperty("variants.Array.data[0].when").managedReferenceValue, baked[0].condition);

            // An Inspector edit afterward leaves the record alone.
            talk.Update();
            talk.FindProperty("variants.Array.data[1].when.n").intValue = 5;
            talk.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(2, ((ProgressAtLeast)baked[1].condition).value);
        }

        // The Inspector's + grows the list the same way, duplicating the last variant.
        [Test]
        public void OnValidate_GrowVariants_NewConditionIsItsOwn() {
            var met = Dialogue("met", "hi");
            var talk = TalkBehaviour(Dialogue("fallback", "hello"), (new ProgressAtLeast(metElder), met));

            talk.Update();
            talk.FindProperty("variants").arraySize = 2;
            talk.ApplyModifiedProperties();
            talk.Update();
            talk.FindProperty("variants.Array.data[1].when.n").intValue = 5;
            talk.ApplyModifiedProperties();
            talk.Update();

            Assert.AreEqual(1, talk.FindProperty("variants.Array.data[0].when.n").intValue);
            Assert.AreEqual(5, talk.FindProperty("variants.Array.data[1].when.n").intValue);
            Assert.AreSame(met, talk.FindProperty("variants.Array.data[1].dialogue").objectReferenceValue);
        }

        [Test]
        public void Bake_VariantWithNoCondition_LogsErrorAndAddsNothing() {
            TalkBehaviour(Dialogue("fallback", "hello"), (null, Dialogue("met", "hi")));

            LogAssert.Expect(LogType.Error, new Regex("talk variant 1. It has no condition"));
            CollectionAssert.IsEmpty(Bake());
        }

        [Test]
        public void Bake_VariantWithBadCondition_LogsErrorAndAddsNothing() {
            TalkBehaviour(Dialogue("fallback", "hello"), (new ProgressAtLeast(metElder, -1), Dialogue("met", "hi")));

            LogAssert.Expect(LogType.Error, new Regex("talk variant 1.*needs a value of 0 or more"));
            CollectionAssert.IsEmpty(Bake());
        }

        [Test]
        public void Bake_VariantWithNoDialogue_LogsErrorAndAddsNothing() {
            TalkBehaviour(Dialogue("fallback", "hello"), (new ProgressAtLeast(metElder), null));

            LogAssert.Expect(LogType.Error, new Regex("talk variant 1. It has no dialogue"));
            CollectionAssert.IsEmpty(Bake());
        }

        [Test]
        public void Bake_VariantExpressionWithNoSpeaker_Warns() {
            var variant = Dialogue("met", "hi");
            var properties = new SerializedObject(variant);
            properties.FindProperty("pages.Array.data[0].expression").stringValue = "happy";
            properties.ApplyModifiedPropertiesWithoutUndo();
            TalkBehaviour(Dialogue("fallback", "hello"), (new ProgressAtLeast(metElder), variant));

            LogAssert.Expect(LogType.Warning, new Regex("dialogue 'met', whose page 1 picks expression 'happy' but has no speaker"));
            Assert.AreEqual(1, Bake().Count);
        }
    }
}

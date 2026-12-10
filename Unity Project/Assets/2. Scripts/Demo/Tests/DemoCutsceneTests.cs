using System.Text.RegularExpressions;
using GridWorld;
using LPE;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Demo.Tests {
    /// <summary>ConditionalCutscene, QuestionCutscene, and GateCutscene, run by the framework's cutscene system.</summary>
    public class DemoCutsceneTests {
        DemoTestWorld test;
        ProgressKeySO wood;
        ProgressKeySO gate;
        EntityID player;

        [SetUp]
        public void SetUp() {
            test = new DemoTestWorld();
            wood = test.ProgressKey("wood");
            gate = test.ProgressKey("gate");
            player = test.SpawnPlayer(Vector2Int.zero, Direction4.up);
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        void ExpectDidNotStart(string pattern) {
            LogAssert.Expect(LogType.Error, new Regex("didn't start.*" + pattern));
        }

        // --- GateCutscene ---

        [Test]
        public void Gate_NoDialogue_RaisesTheKeyAndUnloadsItsFeatures() {
            var blocker = test.SpawnNpc("TEST_blocker", new Vector2Int(0, 2), Direction4.down);
            test.RequestCutscene(new GateCutscene(gate, 1, unloadFeatureIds: "TEST_blocker"));

            test.Tick(2);

            Assert.AreEqual(1, test.GetProgress(gate));
            Assert.IsFalse(test.Exists(blocker));
        }

        [Test]
        public void Gate_KeyAlreadyHigher_KeepsIt() {
            test.SetProgress(gate, 3);
            test.RequestCutscene(new GateCutscene(gate, 1));

            test.Tick();

            Assert.AreEqual(3, test.GetProgress(gate));
        }

        [Test]
        public void Gate_WithDialogue_RaisesOnlyOnceItCloses() {
            var opened = test.Dialogue("Go on through.");
            test.RequestCutscene(new GateCutscene(gate, 1, opened));

            test.Tick();
            Assert.AreSame(opened, test.Posted());
            Assert.AreEqual(0, test.GetProgress(gate));

            test.Answer();
            test.Tick();
            Assert.AreEqual(1, test.GetProgress(gate));
        }

        [Test]
        public void Gate_WithNpcAndDialogue_TurnsItToThePlayerThenWalksItAside() {
            var warden = test.SpawnNpc("TEST_warden", new Vector2Int(0, 1), Direction4.up);
            var opened = test.Dialogue("Go on through.");
            test.RequestCutscene(new GateCutscene(gate, 1, opened, "TEST_warden", Direction4.Enum.right, 2));

            test.Tick();
            Assert.AreEqual(Direction4.down, test.FacingOf(warden));

            test.Answer();
            test.Tick(60);
            Assert.AreEqual(new Vector2Int(2, 1), test.TileOf(warden));
            Assert.AreEqual(1, test.GetProgress(gate));
        }

        [Test]
        public void Gate_WithNpcAndNoDialogue_WalksItAside() {
            var warden = test.SpawnNpc("TEST_warden", new Vector2Int(0, 1), Direction4.up);
            test.RequestCutscene(new GateCutscene(gate, 1, null, "TEST_warden", Direction4.Enum.right, 1));

            test.Tick(30);

            Assert.AreEqual(new Vector2Int(1, 1), test.TileOf(warden));
        }

        [Test]
        public void Gate_WalkWithNoNpc_DoesNotStart() {
            ExpectDidNotStart("names no NPC");
            test.RequestCutscene(new GateCutscene(gate, 1, walkSteps: 1));

            test.Tick();

            Assert.AreEqual(0, test.GetProgress(gate));
        }

        [Test]
        public void Gate_NpcNotLoaded_DoesNotStart() {
            ExpectDidNotStart("TEST_missing");
            test.RequestCutscene(new GateCutscene(gate, 1, npcFeatureId: "TEST_missing"));

            test.Tick();

            Assert.AreEqual(0, test.GetProgress(gate));
        }

        // --- ConditionalCutscene ---

        [Test]
        public void Conditional_Holds_RunsThen() {
            test.SetProgress(wood, 1);
            test.RequestCutscene(new ConditionalCutscene(new ProgressAtLeast(wood), new GateCutscene(gate, 1), new GateCutscene(gate, 2)));

            test.Tick();

            Assert.AreEqual(1, test.GetProgress(gate));
        }

        [Test]
        public void Conditional_DoesNotHold_RunsOtherwise() {
            test.RequestCutscene(new ConditionalCutscene(new ProgressAtLeast(wood), new GateCutscene(gate, 1), new GateCutscene(gate, 2)));

            test.Tick();

            Assert.AreEqual(2, test.GetProgress(gate));
        }

        [Test]
        public void Conditional_DoesNotHoldWithNoOtherwise_DoesNothing() {
            test.RequestCutscene(new ConditionalCutscene(new ProgressAtLeast(wood), new GateCutscene(gate, 1)));

            test.Tick(2);

            Assert.AreEqual(0, test.GetProgress(gate));
        }

        [Test]
        public void Conditional_BrokenCondition_DoesNotStart() {
            ExpectDidNotStart("condition is broken");
            test.RequestCutscene(new ConditionalCutscene(new ProgressIs(null, 1), new GateCutscene(gate, 1)));

            test.Tick();

            Assert.AreEqual(0, test.GetProgress(gate));
        }

        // --- QuestionCutscene ---

        [Test]
        public void Question_Answered_RunsThatChoicesCutscene() {
            var question = test.Dialogue("Which wood?", "Oak", "Pine", "Birch");
            test.RequestCutscene(new QuestionCutscene(question, "",
                new GateCutscene(wood, 1), new GateCutscene(wood, 2), new GateCutscene(wood, 3)));

            test.Tick();
            Assert.AreSame(question, test.Posted());

            test.Answer(1);
            test.Tick(3);

            Assert.AreEqual(2, test.GetProgress(wood));
        }

        [Test]
        public void Question_EmptyChoice_DoesNothing() {
            var question = test.Dialogue("Take it?", "Yes", "No");
            test.RequestCutscene(new QuestionCutscene(question, "", new GateCutscene(wood, 1), null));

            test.Tick();
            test.Answer(1);
            test.Tick(3);

            Assert.AreEqual(0, test.GetProgress(wood));
        }

        [Test]
        public void Question_ChoiceCountMismatch_DoesNotStart() {
            ExpectDidNotStart("has 2 choices, but its cutscene has 1");
            var question = test.Dialogue("Take it?", "Yes", "No");
            test.RequestCutscene(new QuestionCutscene(question, "", new GateCutscene(wood, 1)));

            test.Tick();

            Assert.IsNull(test.Posted());
        }

        [Test]
        public void Question_WithNpc_ChoiceCanWalkIt() {
            var npc = test.SpawnNpc("TEST_performer", new Vector2Int(0, 1), Direction4.up);
            var question = test.Dialogue("Where should I stand?", "Right", "Stay");
            test.RequestCutscene(new QuestionCutscene(question, "TEST_performer",
                new GateCutscene(gate, 1, null, "TEST_performer", Direction4.Enum.right, 1), null));

            test.Tick();
            Assert.AreEqual(Direction4.down, test.FacingOf(npc));

            test.Answer(0);
            test.Tick(40);

            Assert.AreEqual(new Vector2Int(1, 1), test.TileOf(npc));
        }

        [Test]
        public void Question_InsideConditional_OnlyTheFirstPickSticks() {
            var question = test.Dialogue("Take the oak?", "Yes", "No");
            var stack = new ConditionalCutscene(new ProgressIs(wood, 0),
                new QuestionCutscene(question, "", new GateCutscene(wood, 1), null));

            test.RequestCutscene(stack);
            test.Tick();
            test.Answer(0);
            test.Tick(3);
            Assert.AreEqual(1, test.GetProgress(wood));

            test.RequestCutscene(stack);
            test.Tick(2);
            Assert.IsNull(test.Posted());
        }
    }
}

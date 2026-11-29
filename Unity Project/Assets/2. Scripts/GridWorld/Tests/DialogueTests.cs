using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class DialogueTests {
        TestWorld test;
        TestAssets assets;
        GameObject gridObject;
        DialogueUIContext ui;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            assets = new TestAssets();
            gridObject = new GameObject("Grid", typeof(Grid));
            ui = test.world.GetContext<DialogueUIContext>();
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.Object.DestroyImmediate(gridObject);
            assets.Dispose();
            test.Dispose();
        }

        DialogueSO Dialogue(params string[] pages) {
            var dialogue = assets.Create<DialogueSO>();
            dialogue.name = "TestDialogue";
            var properties = new SerializedObject(dialogue);
            var array = properties.FindProperty("pages");
            array.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++) {
                array.GetArrayElementAtIndex(i).stringValue = pages[i];
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        void Play(Action<CutsceneBuildContext, CutsceneBuilder> build) {
            test.RequestCutscene(new LambdaCutscene(build));
        }

        DialogueRequest Posted() {
            return ui.TryGetDialogue(out var request) ? request : null;
        }

        // --- PlayDialogue ---

        [Test]
        public void PlayDialogue_FirstTick_PostsTheDialogueAndLocksThePlayer() {
            var player = test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Dialogue("one");
            Play((ctx, b) => b.PlayDialogue(dialogue));

            test.Tick();

            Assert.AreSame(dialogue, Posted().dialogue);
            Assert.IsTrue(test.IsLocked(player));
        }

        [Test]
        public void PlayDialogue_Unfinished_KeepsWaiting() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Dialogue("one");
            Play((ctx, b) => b.PlayDialogue(dialogue));

            test.Tick(30);

            Assert.AreEqual(1, test.world.runningCutscenes.Count);
            Assert.IsNotNull(Posted());
        }

        [Test]
        public void PlayDialogue_Finished_EndsOnTheNextTickAndClearsIt() {
            var player = test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Dialogue("one");
            bool after = false;
            Play((ctx, b) => {
                b.PlayDialogue(dialogue);
                b.Do(() => after = true);
            });
            test.Tick();

            ui.FinishDialogue();
            Assert.AreEqual(1, test.world.runningCutscenes.Count);

            test.Tick();
            Assert.IsTrue(after);
            Assert.IsNull(Posted());
            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.IsFalse(test.IsLocked(player));
        }

        [Test]
        public void PlayDialogue_NoPages_DropsTheCutsceneWithAnError() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var empty = Dialogue();
            Play((ctx, b) => b.PlayDialogue(empty));

            LogAssert.Expect(LogType.Error, new Regex("didn't start.*no pages"));
            test.Tick();

            Assert.IsNull(Posted());
        }

        [Test]
        public void PostDialogue_WhileOneShows_Throws() {
            var ctx = test.world.GetContext<CutsceneContext>();
            ctx.PostDialogue(new DialogueRequest(Dialogue("one"), null));

            Assert.Throws<InvalidOperationException>(() => {
                ctx.PostDialogue(new DialogueRequest(Dialogue("two"), null));
            });
        }

        [Test]
        public void EndCutscene_AfterAnErrorWithItsDialogueShowing_ClearsIt() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Dialogue("one");
            Play((ctx, b) => b.Parallel(
                x => x.PlayDialogue(dialogue),
                x => x.Do(() => throw new InvalidOperationException("broken"))));

            LogAssert.Expect(LogType.Error, new Regex("stopped after an error"));
            test.Tick();

            Assert.IsNull(Posted());
        }

        [Test]
        public void EndCutscene_AnotherCutscenesDialogue_LeavesIt() {
            var request = new DialogueRequest(Dialogue("one"), null);
            test.world.GetContext<CutsceneContext>().PostDialogue(request);
            Play((ctx, b) => b.Wait(1));

            test.Tick(3);

            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.AreSame(request, Posted());
        }

        // --- Talking ---

        [Test]
        public void TalkCutscene_NpcWithDialogue_FacesThePlayerThenShowsIt() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.up);
            var npc = test.Spawn(new Vector2Int(0, 1), Direction4.up);
            var dialogue = Dialogue("hello");
            test.world.GetContext<WorldSetupContext>().AddDialogue(npc, dialogue);
            test.RequestCutscene(new TalkCutscene(npc));

            test.Tick();

            Assert.AreEqual(Direction4.down, test.FacingOf(npc));
            Assert.AreSame(dialogue, Posted().dialogue);
            Assert.IsTrue(test.IsLocked(npc));
        }

        [Test]
        public void TalkCutscene_NpcWithoutDialogue_DropsTheCutsceneWithAnError() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.up);
            var npc = test.Spawn(new Vector2Int(0, 1), Direction4.up);
            test.RequestCutscene(new TalkCutscene(npc));

            LogAssert.Expect(LogType.Error, new Regex("didn't start.*has no dialogue"));
            test.Tick();

            Assert.IsNull(Posted());
        }

        [Test]
        public void AddDialogue_Twice_Throws() {
            var npc = test.Spawn(Vector2Int.zero, Direction4.down);
            var setup = test.world.GetContext<WorldSetupContext>();
            setup.AddDialogue(npc, Dialogue("one"));

            Assert.Throws<InvalidOperationException>(() => {
                setup.AddDialogue(npc, Dialogue("two"));
            });
        }

        [Test]
        public void Despawn_EntityWithDialogue_RemovesIt() {
            var npc = test.Spawn(Vector2Int.zero, Direction4.down);
            test.world.GetContext<WorldSetupContext>().AddDialogue(npc, Dialogue("one"));

            test.Despawn(npc);

            Assert.AreEqual(0, test.world.components.dialogue.count);
        }

        // --- The text box ---

        [Test]
        public void Sync_NewDialogue_OpensOnTheFirstPage() {
            var box = new DialogueBox();
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(Dialogue("one", "two"), null));

            Assert.IsTrue(box.Sync(ui));

            Assert.IsTrue(box.isOpen);
            Assert.AreEqual("one", box.text);
        }

        [Test]
        public void Advance_ThroughEveryPage_FinishesAndCloses() {
            var box = new DialogueBox();
            var request = new DialogueRequest(Dialogue("one", "two"), null);
            test.world.GetContext<CutsceneContext>().PostDialogue(request);
            box.Sync(ui);

            box.Advance(ui);
            Assert.AreEqual("two", box.text);
            Assert.IsFalse(request.finished);

            box.Advance(ui);
            Assert.IsTrue(request.finished);
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Sync_FinishedDialogueStillPosted_StaysClosed() {
            var box = new DialogueBox();
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(Dialogue("one"), null));
            box.Sync(ui);
            box.Advance(ui);

            Assert.IsFalse(box.Sync(ui));
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Sync_DialogueCleared_Closes() {
            var box = new DialogueBox();
            var request = new DialogueRequest(Dialogue("one"), null);
            var ctx = test.world.GetContext<CutsceneContext>();
            ctx.PostDialogue(request);
            box.Sync(ui);

            ctx.ClearDialogue(request);

            Assert.IsTrue(box.Sync(ui));
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Advance_Closed_DoesNothing() {
            var box = new DialogueBox();

            box.Advance(ui);

            Assert.IsFalse(box.isOpen);
            Assert.IsNull(Posted());
        }

        // --- Talk add-on ---

        WorldInstance Load(params WorldFeatureData[] records) {
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll, records);
            var world = new WorldInstance();
            var catalogue = new WorldFeatureCatalogue();
            catalogue.Register(new NpcFeatureType());
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), new[] { area }, catalogue);
            return world;
        }

        NpcData Npc(params NpcAddonData[] addons) {
            return new NpcData(test.definition, new Vector2Int(1, 1), Direction4.Enum.down, new List<NpcAddonData>(addons));
        }

        [Test]
        public void Load_TalkAddon_GivesTheNpcItsDialogueAndATalkInteraction() {
            var dialogue = Dialogue("hello");

            var world = Load(Npc(new NpcTalkData(dialogue)));

            var id = world.occupancy.Get(new Vector2Int(1, 1));
            Assert.AreSame(dialogue, world.components.dialogue.Get(id));
            Assert.IsInstanceOf<TalkCutscene>(world.interactions.entities.Get(id));
        }

        [Test]
        public void Load_TalkAndInteractAddons_ThrowsNamingArea() {
            var record = Npc(new NpcTalkData(Dialogue("hello")), new NpcInteractData(new SerializableTestCutscene("talk")));

            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(record);
            });
            StringAssert.Contains("'meadow'", error.Message);
            StringAssert.Contains("second interaction", error.Message);
        }

        [Test]
        public void Load_TalkAddonWithNoPages_ThrowsNamingArea() {
            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(Npc(new NpcTalkData(Dialogue())));
            });
            StringAssert.Contains("'meadow'", error.Message);
            StringAssert.Contains("no pages", error.Message);
        }

        List<WorldFeatureData> Bake() {
            var records = new List<WorldFeatureData>();
            var baker = new WorldFeatureBaker("meadow", gridObject.GetComponent<Grid>(), records);
            foreach (var feature in gridObject.GetComponentsInChildren<WorldFeatureBehaviour>()) {
                feature.Bake(baker);
            }
            return records;
        }

        GameObject BakedNpc() {
            var npcObject = new GameObject("Npc");
            npcObject.transform.SetParent(gridObject.transform, false);
            npcObject.transform.position = new Vector3(0.5f, 0.5f);
            var properties = new SerializedObject(npcObject.AddComponent<NpcBehaviour>());
            properties.FindProperty("definition").objectReferenceValue = test.definition;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return npcObject;
        }

        [Test]
        public void Bake_TalkWithNoDialogue_LogsErrorAndAddsNothing() {
            BakedNpc().AddComponent<NpcTalkBehaviour>();

            LogAssert.Expect(LogType.Error, new Regex("talk add-on with no dialogue"));
            CollectionAssert.IsEmpty(Bake());
        }

        [Test]
        public void Bake_SignCutscene_CopyKeepsTheDialogue() {
            var dialogue = Dialogue("a sign");
            var signObject = new GameObject("Sign");
            signObject.transform.SetParent(gridObject.transform, false);
            signObject.transform.position = new Vector3(0.5f, 0.5f);
            var properties = new SerializedObject(signObject.AddComponent<InteractTileBehaviour>());
            properties.FindProperty("cutscene").managedReferenceValue = new ShowDialogueCutscene(dialogue);
            properties.ApplyModifiedPropertiesWithoutUndo();

            var records = Bake();

            var baked = (ShowDialogueCutscene)((InteractTileData)records[0]).cutscene;
            Assert.AreSame(dialogue, baked.shownDialogue);
        }
    }
}

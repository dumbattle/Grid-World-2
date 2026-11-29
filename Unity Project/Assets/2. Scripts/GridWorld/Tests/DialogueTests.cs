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
        List<UnityEngine.Object> created = new List<UnityEngine.Object>();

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
            foreach (var asset in created) {
                UnityEngine.Object.DestroyImmediate(asset);
            }
            created.Clear();
            assets.Dispose();
            test.Dispose();
        }

        DialogueSO Dialogue(params string[] pages) {
            return Dialogue(null, null, pages);
        }

        DialogueSO Dialogue(SpeakerSO speaker, Action<int, SerializedProperty> configurePage, params string[] pages) {
            var dialogue = assets.Create<DialogueSO>();
            dialogue.name = "TestDialogue";
            var properties = new SerializedObject(dialogue);
            properties.FindProperty("speaker").objectReferenceValue = speaker;
            var array = properties.FindProperty("pages");
            array.arraySize = pages.Length;
            for (int i = 0; i < pages.Length; i++) {
                var page = array.GetArrayElementAtIndex(i);
                page.FindPropertyRelative("text").stringValue = pages[i];
                configurePage?.Invoke(i, page);
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        Sprite Icon(string name) {
            var texture = new Texture2D(1, 1);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            sprite.name = name;
            created.Add(texture);
            created.Add(sprite);
            return sprite;
        }

        SpeakerSO Speaker(string displayName, Sprite icon, string expression = null, Sprite expressionIcon = null) {
            var speaker = assets.Create<SpeakerSO>();
            speaker.name = displayName;
            var properties = new SerializedObject(speaker);
            properties.FindProperty("displayName").stringValue = displayName;
            properties.FindProperty("defaultIcon").objectReferenceValue = icon;
            if (expression != null) {
                var expressions = properties.FindProperty("expressions");
                expressions.arraySize = 1;
                var entry = expressions.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("name").stringValue = expression;
                entry.FindPropertyRelative("icon").objectReferenceValue = expressionIcon;
            }
            properties.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
        }

        EntityDefinitionSO Definition(SpeakerSO speaker) {
            var definition = assets.Create<EntityDefinitionSO>();
            var properties = new SerializedObject(definition);
            properties.FindProperty("speaker").objectReferenceValue = speaker;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        DialogueBox Open(DialogueSO dialogue, SpeakerSO entitySpeaker) {
            var box = new DialogueBox();
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(dialogue, null, entitySpeaker));
            box.Sync(ui);
            return box;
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

        // --- Speakers ---

        [Test]
        public void TryGetIcon_EmptyExpression_GivesTheDefaultIcon() {
            var icon = Icon("default");
            var speaker = Speaker("Ann", icon, "happy", Icon("happy"));

            Assert.IsTrue(speaker.TryGetIcon("", out var sprite));
            Assert.AreSame(icon, sprite);
        }

        [Test]
        public void TryGetIcon_KnownExpressionInAnotherCase_GivesItsIcon() {
            var happy = Icon("happy");
            var speaker = Speaker("Ann", Icon("default"), "happy", happy);

            Assert.IsTrue(speaker.TryGetIcon("HAPPY", out var sprite));
            Assert.AreSame(happy, sprite);
        }

        [Test]
        public void TryGetIcon_UnknownExpression_ReturnsFalseWithTheDefaultIcon() {
            var icon = Icon("default");
            var speaker = Speaker("Ann", icon, "happy", Icon("happy"));

            Assert.IsFalse(speaker.TryGetIcon("sad", out var sprite));
            Assert.AreSame(icon, sprite);
        }

        [Test]
        public void Sync_EntitySpeaker_ShowsItsNameAndIcon() {
            var icon = Icon("ann");

            var box = Open(Dialogue("hi"), Speaker("Ann", icon));

            Assert.AreEqual("Ann", box.speakerName);
            Assert.AreSame(icon, box.icon);
        }

        [Test]
        public void Sync_NoSpeaker_ShowsNoNameOrIcon() {
            var box = Open(Dialogue("hi"), null);

            Assert.IsNull(box.speakerName);
            Assert.IsNull(box.icon);
        }

        [Test]
        public void Sync_DialogueSpeaker_ReplacesTheEntitySpeaker() {
            var icon = Icon("bo");
            var dialogue = Dialogue(Speaker("Bo", icon), null, "hi");

            var box = Open(dialogue, Speaker("Ann", Icon("ann")));

            Assert.AreEqual("Bo", box.speakerName);
            Assert.AreSame(icon, box.icon);
        }

        [Test]
        public void Sync_PageSpeaker_ReplacesTheDialogueSpeaker() {
            var cy = Speaker("Cy", Icon("cy"));
            var dialogue = Dialogue(Speaker("Bo", Icon("bo")), (i, page) => {
                page.FindPropertyRelative("speaker").objectReferenceValue = cy;
            }, "hi");

            var box = Open(dialogue, Speaker("Ann", Icon("ann")));

            Assert.AreEqual("Cy", box.speakerName);
            Assert.AreSame(cy.icon, box.icon);
        }

        [Test]
        public void Sync_PageNameAndIcon_ReplaceTheSpeakers() {
            var own = Icon("own");
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative("nameOverride").stringValue = "???";
                page.FindPropertyRelative("iconOverride").objectReferenceValue = own;
                page.FindPropertyRelative("expression").stringValue = "happy";
            }, "hi");

            var box = Open(dialogue, Speaker("Ann", Icon("ann"), "happy", Icon("happy")));

            Assert.AreEqual("???", box.speakerName);
            Assert.AreSame(own, box.icon);
        }

        [Test]
        public void Sync_PageNameWithoutASpeaker_ShowsOnlyTheName() {
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative("nameOverride").stringValue = "Voice";
            }, "hi");

            var box = Open(dialogue, null);

            Assert.AreEqual("Voice", box.speakerName);
            Assert.IsNull(box.icon);
        }

        [Test]
        public void Advance_HiddenNameThenHiddenIcon_HidesEachOnItsOwn() {
            var icon = Icon("ann");
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative(i == 0 ? "hideName" : "hideIcon").boolValue = true;
                page.FindPropertyRelative("nameOverride").stringValue = "Set anyway";
            }, "one", "two");
            var box = Open(dialogue, Speaker("Ann", icon));

            Assert.IsNull(box.speakerName);
            Assert.AreSame(icon, box.icon);

            box.Advance(ui);
            Assert.AreEqual("Set anyway", box.speakerName);
            Assert.IsNull(box.icon);
        }

        [Test]
        public void Advance_PageWithAnExpression_ShowsItsIcon() {
            var happy = Icon("happy");
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative("expression").stringValue = i == 1 ? "happy" : "";
            }, "one", "two");
            var box = Open(dialogue, Speaker("Ann", Icon("ann"), "happy", happy));

            box.Advance(ui);

            Assert.AreSame(happy, box.icon);
        }

        [Test]
        public void Sync_UnknownExpression_ShowsTheDefaultIconWithAWarning() {
            var icon = Icon("ann");
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative("expression").stringValue = "typo";
            }, "hi");

            LogAssert.Expect(LogType.Warning, new Regex("expression 'typo'.*doesn't have"));
            var box = Open(dialogue, Speaker("Ann", icon));

            Assert.AreSame(icon, box.icon);
        }

        [Test]
        public void Advance_LastPage_ClearsTheNameAndIcon() {
            var box = Open(Dialogue("hi"), Speaker("Ann", Icon("ann")));

            box.Advance(ui);

            Assert.IsNull(box.speakerName);
            Assert.IsNull(box.icon);
        }

        [Test]
        public void PlayDialogue_WithoutASpeakingEntity_PostsNoSpeaker() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            Play((ctx, b) => b.PlayDialogue(Dialogue("hi")));

            test.Tick();

            Assert.IsNull(Posted().speaker);
        }

        [Test]
        public void PlayDialogue_SpeakingEntity_PostsItsSpeakerAndLocksIt() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var speaker = Speaker("Ann", Icon("ann"));
            var npc = test.world.GetContext<WorldSetupContext>().SpawnEntity(Definition(speaker), new Vector2Int(0, 1), Direction4.down);
            Play((ctx, b) => b.PlayDialogue(Dialogue("hi"), npc));

            test.Tick();

            Assert.AreSame(speaker, Posted().speaker);
            Assert.IsTrue(test.IsLocked(npc));
        }

        [Test]
        public void PlayDialogue_SpeakingEntityGone_DropsTheCutsceneWithAnError() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var npc = test.Spawn(new Vector2Int(0, 1), Direction4.down);
            test.Despawn(npc);
            Play((ctx, b) => b.PlayDialogue(Dialogue("hi"), npc));

            LogAssert.Expect(LogType.Error, new Regex("didn't start.*doesn't exist"));
            test.Tick();

            Assert.IsNull(Posted());
        }

        [Test]
        public void TalkCutscene_NpcWithASpeaker_PostsItsSpeaker() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.up);
            var speaker = Speaker("Ann", Icon("ann"));
            var npc = test.world.GetContext<WorldSetupContext>().SpawnEntity(Definition(speaker), new Vector2Int(0, 1), Direction4.up);
            test.world.GetContext<WorldSetupContext>().AddDialogue(npc, Dialogue("hello"));
            test.RequestCutscene(new TalkCutscene(npc));

            test.Tick();

            Assert.AreSame(speaker, Posted().speaker);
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

        GameObject BakedNpc(EntityDefinitionSO definition = null) {
            var npcObject = new GameObject("Npc");
            npcObject.transform.SetParent(gridObject.transform, false);
            npcObject.transform.position = new Vector3(0.5f, 0.5f);
            var properties = new SerializedObject(npcObject.AddComponent<NpcBehaviour>());
            properties.FindProperty("definition").objectReferenceValue = definition != null ? definition : test.definition;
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
        public void Bake_ExpressionTheNpcsSpeakerLacks_WarnsAndStillAddsIt() {
            var dialogue = Dialogue(null, (i, page) => {
                page.FindPropertyRelative("expression").stringValue = "typo";
            }, "hi");
            var talk = BakedNpc(Definition(Speaker("Ann", Icon("ann")))).AddComponent<NpcTalkBehaviour>();
            var properties = new SerializedObject(talk);
            properties.FindProperty("dialogue").objectReferenceValue = dialogue;
            properties.ApplyModifiedPropertiesWithoutUndo();

            LogAssert.Expect(LogType.Warning, new Regex("page 1 picks expression 'typo', which speaker 'Ann' doesn't have"));
            var records = Bake();

            Assert.AreEqual(1, records.Count);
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

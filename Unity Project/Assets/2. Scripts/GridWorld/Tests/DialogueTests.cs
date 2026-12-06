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

        EntityID SpawnWith(EntityDefinitionSO definition, Vector2Int tile, Direction4 facing) {
            var setup = test.world.GetContext<FeatureLoadContext>();
            return setup.SpawnEntity(test.area, definition, tile, facing).entity;
        }

        DialogueBox Open(DialogueSO dialogue, SpeakerSO entitySpeaker) {
            return Open(InstantBox(), dialogue, entitySpeaker);
        }

        DialogueBox Open(DialogueBox box, DialogueSO dialogue, SpeakerSO entitySpeaker) {
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(dialogue, null, entitySpeaker));
            box.Sync(ui);
            return box;
        }

        DialogueBoxSettingsSO Settings(int ticksPerCharacter, int blipInterval = 2, AudioClip defaultBlip = null, int blinkTicks = 30) {
            var settings = assets.Create<DialogueBoxSettingsSO>();
            var properties = new SerializedObject(settings);
            properties.FindProperty("ticksPerCharacter").intValue = ticksPerCharacter;
            properties.FindProperty("blipInterval").intValue = blipInterval;
            properties.FindProperty("defaultBlip").objectReferenceValue = defaultBlip;
            properties.FindProperty("indicatorBlinkTicks").intValue = blinkTicks;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return settings;
        }

        // Shows each page at once, for tests about pages rather than the reveal.
        DialogueBox InstantBox() {
            var box = new DialogueBox();
            box.settings = Settings(0);
            return box;
        }

        DialogueBox RevealBox(int ticksPerCharacter, int blipInterval = 2, AudioClip defaultBlip = null, int blinkTicks = 30) {
            var box = new DialogueBox();
            box.settings = Settings(ticksPerCharacter, blipInterval, defaultBlip, blinkTicks);
            return box;
        }

        AudioClip Clip(string name) {
            var clip = AudioClip.Create(name, 16, 1, 22050, false);
            created.Add(clip);
            return clip;
        }

        SpeakerSO BlipSpeaker(AudioClip blip) {
            var speaker = Speaker("Ann", null);
            var properties = new SerializedObject(speaker);
            properties.FindProperty("textBlip").objectReferenceValue = blip;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return speaker;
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
            test.world.GetContext<FeatureLoadContext>().AddDialogue(npc, dialogue);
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
            var setup = test.world.GetContext<FeatureLoadContext>();
            setup.AddDialogue(npc, Dialogue("one"));

            Assert.Throws<InvalidOperationException>(() => {
                setup.AddDialogue(npc, Dialogue("two"));
            });
        }

        [Test]
        public void Despawn_EntityWithDialogue_RemovesIt() {
            var npc = test.Spawn(Vector2Int.zero, Direction4.down);
            test.world.GetContext<FeatureLoadContext>().AddDialogue(npc, Dialogue("one"));

            test.Despawn(npc);

            Assert.AreEqual(0, test.world.components.dialogue.count);
        }

        // --- The text box ---

        [Test]
        public void Sync_NewDialogue_OpensOnTheFirstPage() {
            var box = InstantBox();
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(Dialogue("one", "two"), null));

            Assert.IsTrue(box.Sync(ui));

            Assert.IsTrue(box.isOpen);
            Assert.AreEqual("one", box.text);
        }

        [Test]
        public void Advance_ThroughEveryPage_FinishesAndCloses() {
            var box = InstantBox();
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
            var box = InstantBox();
            test.world.GetContext<CutsceneContext>().PostDialogue(new DialogueRequest(Dialogue("one"), null));
            box.Sync(ui);
            box.Advance(ui);

            Assert.IsFalse(box.Sync(ui));
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Sync_DialogueCleared_Closes() {
            var box = InstantBox();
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
            var box = InstantBox();

            box.Advance(ui);

            Assert.IsFalse(box.isOpen);
            Assert.IsNull(Posted());
        }

        // --- Revealing text ---

        [Test]
        public void CountVisible_Tags_AreNotCounted() {
            Assert.AreEqual(3, DialogueTextReveal.CountVisible("a<b>b</b>c"));
        }

        [Test]
        public void CountVisible_UnclosedBracket_CountsAsALetter() {
            Assert.AreEqual(3, DialogueTextReveal.CountVisible("a<b"));
        }

        [Test]
        public void CountVisible_Empty_IsZero() {
            Assert.AreEqual(0, DialogueTextReveal.CountVisible(""));
            Assert.AreEqual(0, DialogueTextReveal.CountVisible(null));
        }

        [Test]
        public void Build_Partial_KeepsTagsAndHidesTheRest() {
            var output = new System.Text.StringBuilder();

            DialogueTextReveal.Build("a<b>bc</b>d", 2, output);

            Assert.AreEqual("a<b>b<alpha=#00>c</b>d", output.ToString());
        }

        [Test]
        public void Build_HiddenColourTags_AreLeftOut() {
            var output = new System.Text.StringBuilder();

            DialogueTextReveal.Build("ab<color=#FF0000>c</color><#00FF00>d", 1, output);

            Assert.AreEqual("a<alpha=#00>bcd", output.ToString());
        }

        [Test]
        public void Build_AllVisible_AddsNoHideTag() {
            var output = new System.Text.StringBuilder();

            DialogueTextReveal.Build("a<b>b</b>", 5, output);

            Assert.AreEqual("a<b>b</b>", output.ToString());
        }

        [Test]
        public void Build_Empty_AppendsNothing() {
            var output = new System.Text.StringBuilder();

            DialogueTextReveal.Build("", 3, output);

            Assert.AreEqual("", output.ToString());
        }

        [Test]
        public void Sync_Revealing_OpensWithNoLettersShown() {
            var box = Open(RevealBox(2), Dialogue("hello"), null);

            Assert.AreEqual(0, box.visibleCount);
            Assert.AreEqual(5, box.letterCount);
            Assert.IsFalse(box.isPageComplete);
        }

        [Test]
        public void Sync_Instant_ShowsTheWholePage() {
            var box = Open(RevealBox(0), Dialogue("<b>hi</b>"), null);

            Assert.AreEqual(2, box.visibleCount);
            Assert.IsTrue(box.isPageComplete);
        }

        [Test]
        public void Reveal_Ticks_ShowsOneLetterPerSetTicks() {
            var box = Open(RevealBox(2), Dialogue("hello"), null);

            box.Reveal(3);
            Assert.AreEqual(1, box.visibleCount);

            box.Reveal(1);
            Assert.AreEqual(2, box.visibleCount);
        }

        [Test]
        public void Reveal_PastTheEnd_StopsAtThePageLength() {
            var box = Open(RevealBox(1), Dialogue("hi"), null);

            box.Reveal(50);

            Assert.AreEqual(2, box.visibleCount);
            Assert.IsTrue(box.isPageComplete);
        }

        [Test]
        public void Reveal_NoSettings_UsesTheDefaultSpeed() {
            var box = Open(new DialogueBox(), Dialogue("hello"), null);

            box.Reveal(DialogueBoxSettingsSO.DefaultTicksPerCharacter);

            Assert.AreEqual(1, box.visibleCount);
        }

        [Test]
        public void Advance_WhileRevealing_CompletesThePageWithoutTurning() {
            var request = new DialogueRequest(Dialogue("one", "two"), null);
            var box = RevealBox(2);
            test.world.GetContext<CutsceneContext>().PostDialogue(request);
            box.Sync(ui);

            box.Advance(ui);

            Assert.AreEqual(0, box.pageIndex);
            Assert.IsTrue(box.isPageComplete);
            Assert.IsFalse(request.finished);
        }

        [Test]
        public void Advance_PageComplete_TurnsToAnEmptyPage() {
            var box = Open(RevealBox(2), Dialogue("one", "two"), null);
            box.Advance(ui);

            box.Advance(ui);

            Assert.AreEqual(1, box.pageIndex);
            Assert.AreEqual(0, box.visibleCount);
        }

        [Test]
        public void Advance_LastPageWhileRevealing_DoesntFinish() {
            var request = new DialogueRequest(Dialogue("one"), null);
            var box = RevealBox(2);
            test.world.GetContext<CutsceneContext>().PostDialogue(request);
            box.Sync(ui);

            box.Advance(ui);

            Assert.IsTrue(box.isOpen);
            Assert.IsFalse(request.finished);
        }

        [Test]
        public void IsLastPage_OnlyOnTheLastPage() {
            var box = Open(Dialogue("one", "two"), null);
            Assert.IsFalse(box.isLastPage);

            box.Advance(ui);

            Assert.IsTrue(box.isLastPage);
        }

        [Test]
        public void IsIndicatorShown_WhileRevealing_IsFalse() {
            var box = Open(RevealBox(2), Dialogue("hello"), null);

            box.Reveal(2);

            Assert.IsFalse(box.isIndicatorShown);
        }

        [Test]
        public void IsIndicatorShown_PageComplete_Blinks() {
            var box = Open(RevealBox(0, blinkTicks: 10), Dialogue("hi"), null);
            Assert.IsTrue(box.isIndicatorShown);

            box.Reveal(10);
            Assert.IsFalse(box.isIndicatorShown);

            box.Reveal(10);
            Assert.IsTrue(box.isIndicatorShown);
        }

        [Test]
        public void IsIndicatorShown_NoBlink_StaysOn() {
            var box = Open(RevealBox(0, blinkTicks: 0), Dialogue("hi"), null);

            box.Reveal(25);

            Assert.IsTrue(box.isIndicatorShown);
        }

        [Test]
        public void Reveal_Blip_PlaysOnTheFirstLetterThenEveryIntervalSkippingSpaces() {
            var box = Open(RevealBox(1, blipInterval: 2), Dialogue("a b c"), BlipSpeaker(Clip("blip")));

            Assert.IsTrue(box.Reveal(1), "a");
            Assert.IsFalse(box.Reveal(1), "space");
            Assert.IsFalse(box.Reveal(1), "b");
            Assert.IsFalse(box.Reveal(1), "space");
            Assert.IsTrue(box.Reveal(1), "c");
        }

        [Test]
        public void Reveal_ManyLettersAtOnce_BlipsOnce() {
            var box = Open(RevealBox(1, blipInterval: 1), Dialogue("abc"), BlipSpeaker(Clip("blip")));

            Assert.IsTrue(box.Reveal(3));
            Assert.IsTrue(box.isPageComplete);
        }

        [Test]
        public void Reveal_BlipIntervalZero_NeverBlips() {
            var box = Open(RevealBox(1, blipInterval: 0), Dialogue("abc"), BlipSpeaker(Clip("blip")));

            Assert.IsFalse(box.Reveal(1));
            Assert.IsFalse(box.Reveal(1));
        }

        [Test]
        public void Blip_SpeakerHasOne_UsesItsOwn() {
            var own = Clip("own");
            var box = Open(RevealBox(1, defaultBlip: Clip("default")), Dialogue("hi"), BlipSpeaker(own));

            Assert.AreSame(own, box.blip);
        }

        [Test]
        public void Blip_SpeakerHasNone_UsesTheDefault() {
            var fallback = Clip("default");
            var box = Open(RevealBox(1, defaultBlip: fallback), Dialogue("hi"), BlipSpeaker(null));

            Assert.AreSame(fallback, box.blip);
        }

        [Test]
        public void Blip_NoneAnywhere_NeverPlays() {
            var box = Open(RevealBox(1, blipInterval: 1), Dialogue("hi"), null);

            Assert.IsNull(box.blip);
            Assert.IsFalse(box.Reveal(1));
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
            var npc = SpawnWith(Definition(speaker), new Vector2Int(0, 1), Direction4.down);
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
            var npc = SpawnWith(Definition(speaker), new Vector2Int(0, 1), Direction4.up);
            test.world.GetContext<FeatureLoadContext>().AddDialogue(npc, Dialogue("hello"));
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
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), new[] { area }, catalogue);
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

        // --- Choices ---

        DialogueSO Choices(DialogueSO dialogue, int cancelChoice, params string[] choices) {
            var properties = new SerializedObject(dialogue);
            var array = properties.FindProperty("choices");
            array.arraySize = choices.Length;
            for (int i = 0; i < choices.Length; i++) {
                array.GetArrayElementAtIndex(i).stringValue = choices[i];
            }
            properties.FindProperty("cancelChoice").intValue = cancelChoice;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        DialogueRequest Post(DialogueBox box, DialogueSO dialogue) {
            var request = new DialogueRequest(dialogue, null);
            test.world.GetContext<CutsceneContext>().PostDialogue(request);
            box.Sync(ui);
            return request;
        }

        [Test]
        public void IsChoosing_BeforeTheLastPage_IsFalse() {
            var box = InstantBox();
            Post(box, Choices(Dialogue("one", "two"), -1, "Yes", "No"));

            Assert.IsTrue(box.hasChoices);
            Assert.IsFalse(box.isChoosing);
            Assert.IsTrue(box.isIndicatorShown);

            box.Advance(ui);
            Assert.IsTrue(box.isChoosing);
            Assert.AreEqual(0, box.choiceIndex);
            Assert.IsFalse(box.isIndicatorShown);
        }

        [Test]
        public void IsChoosing_LastPageStillRevealing_IsFalse() {
            var box = RevealBox(1);
            Post(box, Choices(Dialogue("abc"), -1, "Yes", "No"));

            box.Reveal(2);
            Assert.IsFalse(box.isChoosing);
            Assert.IsFalse(box.MoveChoice(1));

            box.Reveal(1);
            Assert.IsTrue(box.isChoosing);
        }

        [Test]
        public void IsChoosing_NoChoices_IsFalse() {
            var box = InstantBox();
            Post(box, Dialogue("one"));

            Assert.IsFalse(box.hasChoices);
            Assert.IsFalse(box.isChoosing);
        }

        [Test]
        public void MoveChoice_PastEitherEnd_Stops() {
            var box = InstantBox();
            Post(box, Choices(Dialogue("one"), -1, "A", "B", "C"));

            Assert.IsFalse(box.MoveChoice(-1));
            Assert.AreEqual(0, box.choiceIndex);
            Assert.IsTrue(box.MoveChoice(1));
            Assert.IsTrue(box.MoveChoice(1));
            Assert.IsFalse(box.MoveChoice(1));
            Assert.AreEqual(2, box.choiceIndex);
        }

        [Test]
        public void Advance_Choosing_FinishesWithTheHighlightedChoice() {
            var box = InstantBox();
            var request = Post(box, Choices(Dialogue("one"), -1, "Yes", "No"));

            box.MoveChoice(1);
            box.Advance(ui);

            Assert.IsTrue(request.finished);
            Assert.AreEqual(1, request.choice);
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Advance_NoChoices_FinishesWithNoChoice() {
            var box = InstantBox();
            var request = Post(box, Dialogue("one"));

            box.Advance(ui);

            Assert.IsTrue(request.finished);
            Assert.AreEqual(-1, request.choice);
        }

        [Test]
        public void Cancel_Choosing_FinishesWithTheCancelChoice() {
            var box = InstantBox();
            var request = Post(box, Choices(Dialogue("one"), 1, "Yes", "No"));

            Assert.IsTrue(box.Cancel(ui));

            Assert.IsTrue(request.finished);
            Assert.AreEqual(1, request.choice);
            Assert.IsFalse(box.isOpen);
        }

        [Test]
        public void Cancel_NoCancelChoice_DoesNothing() {
            var box = InstantBox();
            var request = Post(box, Choices(Dialogue("one"), -1, "Yes", "No"));

            Assert.IsFalse(box.Cancel(ui));

            Assert.IsFalse(request.finished);
            Assert.IsTrue(box.isOpen);
        }

        [Test]
        public void Cancel_BeforeTheChoicesShow_DoesNothing() {
            var box = InstantBox();
            var request = Post(box, Choices(Dialogue("one", "two"), 1, "Yes", "No"));

            Assert.IsFalse(box.Cancel(ui));

            Assert.IsFalse(request.finished);
            Assert.AreEqual(0, box.pageIndex);
        }

        [Test]
        public void Sync_NextDialogue_StartsOnTheFirstChoice() {
            var box = InstantBox();
            var first = Choices(Dialogue("one"), -1, "Yes", "No");
            Post(box, first);
            box.MoveChoice(1);
            box.Advance(ui);
            test.world.GetContext<CutsceneContext>().ClearDialogue(Posted());

            Post(box, Choices(Dialogue("two"), -1, "Yes", "No"));

            Assert.AreEqual(0, box.choiceIndex);
        }

        [Test]
        public void FinishDialogue_ChoiceOutOfRange_Throws() {
            var box = InstantBox();
            Post(box, Choices(Dialogue("one"), -1, "Yes", "No"));

            Assert.Throws<ArgumentOutOfRangeException>(() => ui.FinishDialogue(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => ui.FinishDialogue(-2));
        }

        [Test]
        public void PlayDialogue_ReturnsTheRequestItPosts() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Dialogue("one");
            DialogueRequest returned = null;
            Play((ctx, b) => returned = b.PlayDialogue(dialogue));

            test.Tick();

            Assert.IsNotNull(returned);
            Assert.AreSame(returned, Posted());
            Assert.AreEqual(-1, returned.choice);
        }

        [Test]
        public void PlayDialogue_CancelChoiceOutOfRange_DropsTheCutsceneWithAnError() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var dialogue = Choices(Dialogue("one"), 2, "Yes", "No");
            Play((ctx, b) => b.PlayDialogue(dialogue));

            LogAssert.Expect(LogType.Error, new Regex("didn't start.*cancel choice 2"));
            test.Tick();

            Assert.IsNull(Posted());
        }

        [Test]
        public void Extend_AfterAChoice_BranchesOnIt() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.down);
            var question = Choices(Dialogue("question"), -1, "Yes", "No");
            var yes = Dialogue("yes");
            var no = Dialogue("no");
            Play((ctx, b) => {
                var answer = b.PlayDialogue(question);
                b.Extend((next, nb) => {
                    nb.PlayDialogue(answer.choice == 0 ? yes : no);
                });
            });
            test.Tick();

            ui.FinishDialogue(1);
            // Enough ticks to clear the question, run the extender, and post the answer.
            test.Tick(3);

            Assert.AreSame(no, Posted().dialogue);
        }

        // --- Box styles ---

        DialogueSO AtTop(DialogueSO dialogue) {
            var properties = new SerializedObject(dialogue);
            properties.FindProperty("position").enumValueIndex = (int)DialogueBoxPosition.Top;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return dialogue;
        }

        [Test]
        public void Position_TopDialogueOpen_IsTop() {
            var box = InstantBox();
            Post(box, AtTop(Dialogue("one")));

            Assert.AreEqual(DialogueBoxPosition.Top, box.position);
        }

        [Test]
        public void Position_DefaultDialogueOpen_IsBottom() {
            var box = InstantBox();
            Post(box, Dialogue("one"));

            Assert.AreEqual(DialogueBoxPosition.Bottom, box.position);
        }

        [Test]
        public void Position_ClosedAfterATopDialogue_IsBottom() {
            var box = InstantBox();
            Post(box, AtTop(Dialogue("one")));

            box.Advance(ui);

            Assert.IsFalse(box.isOpen);
            Assert.AreEqual(DialogueBoxPosition.Bottom, box.position);
        }

        // --- Fast forwarding ---

        [Test]
        public void Run_SpeakerRemovedDuringDialogue_SkipsItWithTheCancelChoice() {
            test.SpawnPlayer(Vector2Int.zero, Direction4.right);
            var npc = test.Spawn(new Vector2Int(1, 0), Direction4.left);
            var dialogue = Choices(Dialogue("one"), 1, "Yes", "No");
            int picked = -2;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                var request = b.PlayDialogue(dialogue, npc);
                b.Extend((extendCtx, extended) => picked = request.choice);
            }));
            test.Tick(2);
            Assert.IsTrue(ui.TryGetDialogue(out _));

            test.RequestRemove(npc);
            test.Tick();

            Assert.AreEqual(1, picked);
            Assert.IsFalse(ui.TryGetDialogue(out _));
            Assert.AreEqual(0, test.world.runningCutscenes.Count);
        }

        [Test]
        public void SkipDialogue_AlreadyFinishedByThePlayer_KeepsTheirChoice() {
            var dialogue = Choices(Dialogue("one"), 1, "Yes", "No");
            var request = new DialogueRequest(dialogue, null);
            var ctx = test.world.GetContext<CutsceneContext>();
            ctx.PostDialogue(request);
            ui.FinishDialogue(0);

            ctx.SkipDialogue(request);

            Assert.AreEqual(0, request.choice);
            Assert.IsFalse(ui.TryGetDialogue(out _));
        }

        [Test]
        public void DefaultStyleSheet_Load_IsFound() {
            var sheet = Resources.Load<UnityEngine.UIElements.StyleSheet>(DialogueBoxBehaviour.DefaultStyleSheetPath);

            Assert.IsNotNull(sheet);
        }
    }
}

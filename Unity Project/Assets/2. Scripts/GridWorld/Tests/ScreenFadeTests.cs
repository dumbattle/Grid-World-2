using System;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class ScreenFadeTests {
        TestWorld test;
        EntityID player;
        ScreenFadeUIContext ui;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            player = test.SpawnPlayer(Vector2Int.zero, Direction4.right);
            ui = test.world.GetContext<ScreenFadeUIContext>();
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        ScreenFadeState fade => test.world.screenFade;

        // As the fade UI does between ticks, finishing every fade at once.
        void TickFinishingFades(int ticks) {
            for (int i = 0; i < ticks; i++) {
                test.Tick();
                if (ui.IsFadePending()) {
                    ui.MarkFadeReached();
                }
            }
        }

        [Test]
        public void FadeOut_NotYetReached_WaitsWithTheTargetSet() {
            bool after = false;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
                b.Do(() => after = true);
            }));

            test.Tick(10);

            Assert.AreEqual(ScreenFadeTarget.Black, fade.target);
            Assert.IsTrue(ui.IsFadePending());
            Assert.IsFalse(after);
            Assert.IsTrue(fade.isHeld);
        }

        [Test]
        public void FadeOut_Reached_CarriesOnInTheNextTick() {
            bool after = false;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
                b.Do(() => after = true);
            }));
            test.Tick();

            ui.MarkFadeReached();
            test.Tick();

            Assert.IsTrue(after);
        }

        [Test]
        public void FadeOutThenIn_Finished_ReleasesTheFadeClear() {
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
                b.FadeIn();
            }));

            TickFinishingFades(10);

            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.IsFalse(fade.isHeld);
            Assert.AreEqual(ScreenFadeTarget.Clear, fade.target);
            Assert.IsFalse(ui.IsFadePending());
        }

        [Test]
        public void Request_FadeHeldByAnother_DropsTheNewCutscene() {
            int secondBuilds = 0;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
            }));
            test.Tick();
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                secondBuilds++;
                b.FadeOut();
            }));

            LogAssert.Expect(LogType.Log, new Regex("holds the screen fade"));
            test.Tick();

            Assert.AreEqual(1, secondBuilds);
            Assert.AreEqual(1, test.world.runningCutscenes.Count);
        }

        [Test]
        public void Request_FadeHeldButNotUsed_Starts() {
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
            }));
            test.Tick();
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.Wait(5);
            }));

            test.Tick();

            Assert.AreEqual(2, test.world.runningCutscenes.Count);
        }

        [Test]
        public void EndCutscene_LeftBlack_FadesBackInWithAWarning() {
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
            }));
            test.Tick();
            ui.MarkFadeReached();

            LogAssert.Expect(LogType.Warning, new Regex("faded out"));
            test.Tick();

            Assert.IsFalse(fade.isHeld);
            Assert.AreEqual(ScreenFadeTarget.Clear, fade.target);
            Assert.IsTrue(ui.IsFadePending());
        }

        [Test]
        public void Extend_FadesWhenNotBuiltWithIt_StopsTheCutscene() {
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.Lock(player);
                b.Extend((extendCtx, extended) => extended.FadeOut());
            }));

            LogAssert.Expect(LogType.Error, new Regex("uses the screen fade"));
            test.Tick(2);

            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.IsFalse(fade.isHeld);
        }

        [Test]
        public void Run_LockedEntityRemovedWhileFadedOut_FastForwardsToClearAlreadyReached() {
            var npc = test.Spawn(new Vector2Int(0, 2), Direction4.right);
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.FadeOut();
                b.Walk(npc, Direction4.right, 2);
                b.FadeIn();
            }));
            test.Tick();
            ui.MarkFadeReached();
            test.Tick(3);

            test.RequestRemove(npc);
            test.Tick();

            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.IsFalse(fade.isHeld);
            Assert.AreEqual(ScreenFadeTarget.Clear, fade.target);
            // Snapped by the fade in, not left black for the cutscene's end to fade back in.
            Assert.IsFalse(ui.IsFadePending());
        }

        [Test]
        public void SnapFadeTarget_Black_IsReachedAtOnce() {
            test.world.GetContext<CutsceneContext>().SnapFadeTarget(ScreenFadeTarget.Black);

            Assert.AreEqual(ScreenFadeTarget.Black, fade.target);
            Assert.IsFalse(ui.IsFadePending());
        }
    }
}

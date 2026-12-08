using System;
using NUnit.Framework;
using UnityEditor;

namespace GridWorld.Tests {
    public class ProgressTests {
        class ReadContext : WorldFunctionContext, IPerm_ReadProgress { }
        class AdvanceContext : WorldFunctionContext, IPerm_AdvanceProgress { }

        TestWorld test;
        TestAssets assets;
        ReadContext read;
        AdvanceContext advance;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            assets = new TestAssets();
            read = test.world.GetContext<ReadContext>();
            advance = test.world.GetContext<AdvanceContext>();
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
            assets.Dispose();
        }

        ProgressKeySO Key(string id) {
            var key = assets.Create<ProgressKeySO>();
            key.name = $"TEST_{id}";
            var serialized = new SerializedObject(key);
            serialized.FindProperty("id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return key;
        }

        // --- Functions ---

        [Test]
        public void GetProgress_NeverSet_ReadsZero() {
            Assert.AreEqual(0, read.GetProgress(Key("met_elder")));
        }

        [Test]
        public void AdvanceProgress_Twice_Adds() {
            var key = Key("battles_won");
            advance.AdvanceProgress(key, 2);
            advance.AdvanceProgress(key, 3);
            Assert.AreEqual(5, read.GetProgress(key));
        }

        [Test]
        public void RaiseProgress_Lower_KeepsTheHigherValue() {
            var key = Key("chapter");
            advance.RaiseProgress(key, 5);
            advance.RaiseProgress(key, 3);
            Assert.AreEqual(5, read.GetProgress(key));
        }

        [Test]
        public void RaiseProgress_Higher_Raises() {
            var key = Key("chapter");
            advance.RaiseProgress(key, 2);
            advance.RaiseProgress(key, 4);
            Assert.AreEqual(4, read.GetProgress(key));
        }

        [Test]
        public void AdvanceProgress_Negative_Throws() {
            var key = Key("chapter");
            advance.AdvanceProgress(key, 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => advance.AdvanceProgress(key, -1));
            Assert.AreEqual(2, read.GetProgress(key));
        }

        [Test]
        public void RaiseProgress_Negative_Throws() {
            Assert.Throws<ArgumentOutOfRangeException>(() => advance.RaiseProgress(Key("chapter"), -1));
        }

        [Test]
        public void GetProgress_NullKey_Throws() {
            Assert.Throws<ArgumentNullException>(() => read.GetProgress(null));
        }

        [Test]
        public void AdvanceProgress_EmptyId_Throws() {
            Assert.Throws<ArgumentException>(() => advance.AdvanceProgress(Key(""), 1));
        }

        [Test]
        public void AdvanceProgress_BadlyFormedId_Throws() {
            Assert.Throws<ArgumentException>(() => advance.AdvanceProgress(Key("met elder"), 1));
        }

        [Test]
        public void GetProgress_IdsDifferingByCase_ShareAValue() {
            advance.AdvanceProgress(Key("Met_Elder"), 1);
            Assert.AreEqual(1, read.GetProgress(Key("met_elder")));
        }

        // --- Cutscene steps ---

        [Test]
        public void AdvanceStep_Runs_AppliesOnItsTick() {
            var key = Key("met_elder");
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.Wait(2);
                b.AdvanceProgress(key);
            }));

            test.Tick(2);
            Assert.AreEqual(0, read.GetProgress(key));
            test.Tick();
            Assert.AreEqual(1, read.GetProgress(key));
        }

        [Test]
        public void RaiseStep_Runs_RaisesTheValue() {
            var key = Key("chapter");
            test.RequestCutscene(new LambdaCutscene((ctx, b) => b.RaiseProgress(key, 3)));
            test.Tick();
            Assert.AreEqual(3, read.GetProgress(key));
        }

        [Test]
        public void Extend_AfterAdvanceStep_ReadsTheNewValue() {
            var key = Key("met_elder");
            int seen = -1;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.AdvanceProgress(key);
                b.Extend((extendCtx, extended) => {
                    seen = extendCtx.GetProgress(key);
                });
            }));
            test.Tick(2);
            Assert.AreEqual(1, seen);
        }

        [Test]
        public void AdvanceStep_NegativeAmount_ThrowsWhenBuilt() {
            var builtWithError = false;
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                try {
                    b.AdvanceProgress(Key("chapter"), -1);
                } catch (ArgumentOutOfRangeException) {
                    builtWithError = true;
                }
            }));
            test.Tick();
            Assert.IsTrue(builtWithError);
        }

        [Test]
        public void AdvanceStep_CutsceneFastForwarded_StillApplies() {
            var key = Key("met_elder");
            var a = test.Spawn(UnityEngine.Vector2Int.zero, LPE.Direction4.right);
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.Walk(a, LPE.Direction4.right, 3);
                b.AdvanceProgress(key);
            }));
            test.Tick(5);

            test.Despawn(a);
            test.Tick();

            Assert.AreEqual(1, read.GetProgress(key));
            Assert.AreEqual(0, test.world.runningCutscenes.Count);
        }
    }
}

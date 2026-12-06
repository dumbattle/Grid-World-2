using System;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class FeatureLifecycleTests {
        TestWorld test;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        [Test]
        public void SpawnEntity_NoId_GeneratesOneFromTheParentsPrefixThatNeverRepeats() {
            var first = test.Spawn(Vector2Int.zero, Direction4.down);
            var firstId = test.world.components.featureId.Get(first);
            test.RequestRemove(first);
            test.Tick();

            var second = test.Spawn(Vector2Int.zero, Direction4.down);

            var secondId = test.world.components.featureId.Get(second);
            StringAssert.StartsWith(TestWorld.AreaId + "#", firstId);
            StringAssert.StartsWith(TestWorld.AreaId + "#", secondId);
            Assert.AreNotEqual(firstId, secondId);
        }

        [Test]
        public void SpawnEntity_PlayerWithNoId_UsesTheGlobalPrefix() {
            var player = test.SpawnPlayer(Vector2Int.zero, Direction4.down);

            StringAssert.StartsWith("global#", test.world.components.featureId.Get(player));
        }

        [Test]
        public void SpawnEntity_OccupiedTile_AddsNoFeature() {
            test.Spawn(Vector2Int.zero, Direction4.down);

            Assert.Throws<InvalidOperationException>(() => test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down));
            Assert.IsFalse(test.world.featureId2feature.ContainsKey("TEST_Greeter"));
        }

        [Test]
        public void SpawnEntity_GivesTheEntityItsFeatureId() {
            var feature = test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);

            Assert.AreEqual("TEST_Greeter", test.world.components.featureId.Get(feature.entity));
            Assert.AreSame(test.area, feature.parent);
            Assert.IsTrue(feature.isLoaded);
        }

        [Test]
        public void AddFeature_SameFeatureTwice_Throws() {
            var feature = test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);
            var setup = test.world.GetContext<FeatureLoadContext>();

            Assert.Throws<InvalidOperationException>(() => setup.AddFeature(feature, test.area, "TEST_Other"));
        }

        [Test]
        public void RequestUnloadFeature_BeforeTheTick_UnloadsNothingYet() {
            var feature = test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);

            test.RequestUnload("TEST_Greeter");

            Assert.IsTrue(feature.isLoaded);
            Assert.IsTrue(test.Exists(feature.entity));
        }

        [Test]
        public void RequestUnloadFeature_NextTick_ItsParentUnloadsIt() {
            var feature = test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);

            test.RequestUnload("test_greeter");
            test.Tick();

            Assert.IsFalse(feature.isLoaded);
            Assert.IsFalse(test.Exists(feature.entity));
            Assert.IsFalse(test.world.featureId2feature.ContainsKey("TEST_Greeter"));
            Assert.IsFalse(test.world.occupancy.Get(Vector2Int.zero).IsValid());
        }

        [Test]
        public void RequestRemoveEntity_NextTick_UnloadsItsFeature() {
            var feature = test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);

            test.RequestRemove(feature.entity);
            test.Tick();

            Assert.IsFalse(feature.isLoaded);
            Assert.IsFalse(test.Exists(feature.entity));
        }

        [Test]
        public void RequestUnloadFeature_Twice_SecondUnloadsNothingAndLogs() {
            test.SpawnFeature("TEST_Greeter", Vector2Int.zero, Direction4.down);

            test.RequestUnload("TEST_Greeter");
            test.RequestUnload("TEST_Greeter");
            LogAssert.Expect(LogType.Log, new Regex("'TEST_Greeter' unloaded nothing, because it isn't loaded"));
            test.Tick();
        }

        [Test]
        public void RequestRemoveEntity_Player_GlobalParentRefusesWithAWarning() {
            var player = test.SpawnPlayer(Vector2Int.zero, Direction4.down);

            test.RequestRemove(player);
            LogAssert.Expect(LogType.Warning, new Regex("unloaded nothing, because its parent GlobalFeatureParent refused"));
            test.Tick();

            Assert.IsTrue(test.Exists(player));
        }

        [Test]
        public void RequestRemoveEntity_EntityGone_LogsAndQueuesNothing() {
            var id = test.Spawn(Vector2Int.zero, Direction4.down);
            test.Despawn(id);

            LogAssert.Expect(LogType.Log, new Regex("removed nothing, because it doesn't exist"));
            test.RequestRemove(id);

            Assert.AreEqual(0, test.world.unloadRequests.Count);
        }
    }
}

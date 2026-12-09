using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class LoadConditionTests {
        class AdvanceContext : WorldFunctionContext, IPerm_AdvanceProgress { }

        const int Town = 0;
        static readonly Vector2Int PlayerTile = new Vector2Int(1, 1);
        static readonly Vector2Int ElderTile = new Vector2Int(5, 5);
        static readonly Vector2Int FriendTile = new Vector2Int(6, 5);

        TestAssets assets;
        EntityDefinitionSO definition;
        ProgressKeySO metElder;
        WorldFeatureCatalogue catalogue;
        WorldInstance world;
        PhaseExecutionManager phases;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
            definition = assets.Create<EntityDefinitionSO>();
            metElder = assets.ProgressKey("met_elder");
            catalogue = TestWorld.BuiltInCatalogue();
        }

        [TearDown]
        public void TearDown() {
            assets.Dispose();
        }

        // The bake sets these through internal methods, which tests can't reach.
        static T WithLoadWhen<T>(T record, ProgressCondition condition) where T : IdentifiedFeatureData {
            typeof(IdentifiedFeatureData)
                .GetField("loadCondition", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(record, condition);
            return record;
        }

        static void SetId(IdentifiedFeatureData record, string id) {
            typeof(IdentifiedFeatureData)
                .GetField("featureId", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(record, id);
        }

        NpcData Npc(Vector2Int tile, ProgressCondition loadWhen = null) {
            return WithLoadWhen(new NpcData(definition, tile, Direction4.Enum.down, new List<NpcAddonData>()), loadWhen);
        }

        // A town with the player spawn, an elder who always loads, and the records given.
        AreaDataSO TownWith(params WorldFeatureData[] records) {
            var all = new List<WorldFeatureData> {
                new PlayerSpawnData(definition, PlayerTile, Direction4.Enum.down),
                Npc(ElderTile),
            };
            all.AddRange(records);
            return assets.Area("town", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll, all.ToArray());
        }

        void Start(AreaDataSO town) {
            world = new WorldInstance();
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), new[] { town }, catalogue);
            phases = new PhaseExecutionManager(catalogue);
        }

        void SetActive(bool active) {
            world.GetContext<AreaActivationContext>().SetAreaActive(Town, active);
        }

        void Tick() {
            phases.Tick(world);
        }

        void Advance(ProgressKeySO key) {
            world.GetContext<AdvanceContext>().AdvanceProgress(key, 1);
        }

        bool HasEntityAt(Vector2Int tile) {
            return world.occupancy.Get(tile).IsValid();
        }

        LoadedArea TownArea() {
            world.GetContext<FeatureLoadContext>().TryGetLoadedArea("town", out var area);
            return area;
        }

        // --- Loading ---

        [Test]
        public void Tick_ConditionFails_SkipsTheRecordButLoadsTheRest() {
            Start(TownWith(Npc(FriendTile, new ProgressAtLeast(metElder))));
            SetActive(true);

            Tick();

            Assert.IsTrue(world.areas.IsLoaded(Town));
            Assert.IsTrue(HasEntityAt(ElderTile));
            Assert.IsFalse(HasEntityAt(FriendTile));
            Assert.IsFalse(TownArea().TryGetSlot(2, out _));
        }

        [Test]
        public void Tick_ConditionHolds_LoadsTheRecord() {
            Start(TownWith(Npc(FriendTile, new ProgressNot(new ProgressAtLeast(metElder)))));
            SetActive(true);

            Tick();

            Assert.IsTrue(HasEntityAt(FriendTile));
        }

        [Test]
        public void Tick_ProgressAdvancesWhileLoaded_DoesNotLoadUntilTheAreaReloads() {
            Start(TownWith(Npc(FriendTile, new ProgressAtLeast(metElder))));
            SetActive(true);
            Tick();

            Advance(metElder);
            Tick();
            Assert.IsFalse(HasEntityAt(FriendTile));

            SetActive(false);
            Tick();
            SetActive(true);
            Tick();
            Assert.IsTrue(HasEntityAt(FriendTile));
        }

        [Test]
        public void Tick_ConditionStopsHolding_UnloadsOnlyWithTheArea() {
            Start(TownWith(Npc(FriendTile, new ProgressNot(new ProgressAtLeast(metElder)))));
            SetActive(true);
            Tick();

            Advance(metElder);
            Tick();
            Assert.IsTrue(HasEntityAt(FriendTile));

            SetActive(false);
            Tick();
            SetActive(true);
            Tick();
            Assert.IsFalse(HasEntityAt(FriendTile));
        }

        [Test]
        public void LoadAll_ConditionFails_DoesNotCountTheRecord() {
            Start(TownWith(Npc(FriendTile, new ProgressAtLeast(metElder))));

            int loaded = TownArea().LoadAll(world.GetContext<FeatureLoadContext>(), catalogue);

            Assert.AreEqual(1, loaded);
        }

        [Test]
        public void LoadRecord_IgnoringConditions_LoadsAnyway() {
            Start(TownWith(Npc(FriendTile, new ProgressAtLeast(metElder))));

            bool loaded = TownArea().LoadRecord(world.GetContext<FeatureLoadContext>(), 2, catalogue, ignoreConditions: true);

            Assert.IsTrue(loaded);
            Assert.IsTrue(HasEntityAt(FriendTile));
        }

        [Test]
        public void LoadRecord_BadCondition_ThrowsNamingTheAreaAndRecord() {
            var friend = Npc(FriendTile, new ProgressAtLeast(metElder, -1));
            SetId(friend, "TEST_friend");
            Start(TownWith(friend));

            var error = Assert.Throws<InvalidOperationException>(
                () => TownArea().LoadRecord(world.GetContext<FeatureLoadContext>(), 2, catalogue, ignoreConditions: true));

            StringAssert.Contains("'town'", error.Message);
            StringAssert.Contains("'TEST_friend' has a bad load condition", error.Message);
            Assert.IsFalse(HasEntityAt(FriendTile));
        }

        [Test]
        public void LoadAll_BadCondition_LogsItAndLoadsTheRest() {
            Start(TownWith(Npc(FriendTile, new ProgressAtLeast(null))));
            LogAssert.Expect(LogType.Error, new Regex("'town'.*bad load condition.*no progress key"));

            int loaded = TownArea().LoadAll(world.GetContext<FeatureLoadContext>(), catalogue);

            Assert.AreEqual(1, loaded);
            Assert.IsTrue(HasEntityAt(ElderTile));
        }

        [Test]
        public void Startup_PlayerSpawnWithCondition_Throws() {
            var town = assets.Area("town", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll,
                WithLoadWhen(new PlayerSpawnData(definition, PlayerTile, Direction4.Enum.down), new ProgressAtLeast(metElder)));

            var error = Assert.Throws<InvalidOperationException>(() => Start(town));

            StringAssert.Contains("'town'", error.Message);
            StringAssert.Contains("loads with the world", error.Message);
        }

        // --- Load check ---

        [Test]
        public void CheckArea_ConditionFails_StillChecksTheRecord() {
            var town = TownWith(WithLoadWhen(new TriggerData(new Vector2Int(3, 3), Vector2Int.one, null), new ProgressAtLeast(metElder)));

            var errors = WorldLoadCheck.CheckArea(new[] { town }, "town", catalogue);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("no cutscene", errors[0]);
        }

        [Test]
        public void CheckArea_BadCondition_ReportsIt() {
            var town = TownWith(Npc(FriendTile, new ProgressAll()));

            var errors = WorldLoadCheck.CheckArea(new[] { town }, "town", catalogue);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("All condition has no conditions", errors[0]);
        }

        [Test]
        public void CheckArea_GoodConditions_LoadsAndUnloadsCleanly() {
            var town = TownWith(Npc(FriendTile, new ProgressAtLeast(metElder)), Npc(new Vector2Int(7, 7), new ProgressNot(new ProgressAtLeast(metElder))));

            CollectionAssert.IsEmpty(WorldLoadCheck.CheckArea(new[] { town }, "town", catalogue));
        }

        [Test]
        public void CheckArea_PlayerSpawnWithCondition_ReportsIt() {
            var town = assets.Area("town", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll,
                WithLoadWhen(new PlayerSpawnData(definition, PlayerTile, Direction4.Enum.down), new ProgressAtLeast(metElder)));

            var errors = WorldLoadCheck.CheckArea(new[] { town }, "town", catalogue);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("loads with the world", errors[0]);
        }

        // --- Bake ---

        // Bakes one NPC whose load condition is set through the Inspector's serialized properties.
        static ProgressCondition BakeCondition(GameObject gridObject, EntityDefinitionSO definition, ProgressCondition loadWhen, out SerializedObject properties) {
            var npcObject = new GameObject("Npc");
            npcObject.transform.SetParent(gridObject.transform, false);
            properties = new SerializedObject(npcObject.AddComponent<NpcBehaviour>());
            properties.FindProperty("definition").objectReferenceValue = definition;
            properties.FindProperty("loadWhen").managedReferenceValue = loadWhen;
            properties.ApplyModifiedPropertiesWithoutUndo();

            var records = new List<WorldFeatureData>();
            npcObject.GetComponent<NpcBehaviour>().Bake(new WorldFeatureBaker("town", gridObject.GetComponent<Grid>(), records));
            Assert.AreEqual(1, records.Count);
            return ((IdentifiedFeatureData)records[0]).loadWhen;
        }

        [Test]
        public void Bake_FeatureWithCondition_CopiesItOntoTheRecord() {
            var gridObject = new GameObject("Grid", typeof(Grid));
            try {
                var condition = BakeCondition(gridObject, definition, new ProgressAtLeast(metElder, 2), out var properties) as ProgressAtLeast;

                Assert.IsNotNull(condition);
                Assert.AreNotSame(properties.FindProperty("loadWhen").managedReferenceValue, condition);
                Assert.AreSame(metElder, condition.progressKey);
                Assert.AreEqual(2, condition.value);
            }
            finally {
                UnityEngine.Object.DestroyImmediate(gridObject);
            }
        }

        [Test]
        public void Bake_NestedCondition_EditingTheSceneAfterwardLeavesTheRecordAlone() {
            var gridObject = new GameObject("Grid", typeof(Grid));
            try {
                var battlesWon = assets.ProgressKey("battles_won");
                var condition = BakeCondition(gridObject, definition,
                    new ProgressAll(new ProgressAtLeast(metElder), new ProgressNot(new ProgressAtLeast(battlesWon, 2))), out var properties);
                Start(TownWith());
                var read = world.GetContext<FeatureLoadContext>();
                Advance(metElder);
                Assert.IsTrue(condition.Holds(read));

                // Raise the nested At Least from 1 to 5 in the scene, as an Inspector edit would.
                properties.Update();
                properties.FindProperty("loadWhen.conditions.Array.data[0].n").intValue = 5;
                properties.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsFalse(((ProgressCondition)properties.FindProperty("loadWhen").managedReferenceValue).Holds(read));

                Assert.IsNull(condition.FindError());
                Assert.IsTrue(condition.Holds(read));
                Advance(battlesWon);
                Advance(battlesWon);
                Assert.IsFalse(condition.Holds(read));
            }
            finally {
                UnityEngine.Object.DestroyImmediate(gridObject);
            }
        }
    }
}

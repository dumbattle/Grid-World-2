using System;
using System.Collections.Generic;
using LPE;
using NUnit.Framework;
using UnityEngine;

namespace GridWorld.Tests {
    public class WorldLoadCheckTests {
        class LeakyData : WorldFeatureData {
            public Vector2Int tile;
        }

        // Adds a trigger but forgets to remove it.
        class LeakyFeature : LoadedFeature {
            protected override void OnUnload(FeatureUnloadContext ctx) { }
        }

        class LeakyType : WorldFeatureType<LeakyData> {
            protected override LoadedFeature Load(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, LeakyData data) {
                ctx.TryAddTriggers(new RectInt(area.ToWorldTile(data.tile), Vector2Int.one), new SerializableTestCutscene(), out _);
                var feature = new LeakyFeature();
                ctx.AddFeature(feature, parent);
                return feature;
            }
        }

        TestAssets assets;
        EntityDefinitionSO definition;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
            definition = assets.Create<EntityDefinitionSO>();
        }

        [TearDown]
        public void TearDown() {
            assets.Dispose();
        }

        static WorldFeatureCatalogue BuiltIn() {
            var catalogue = new WorldFeatureCatalogue();
            WorldFeatureTypesSO.RegisterBuiltIn(catalogue);
            return catalogue;
        }

        // Every built-in type, with the player spawn's area next to the house its door leads to.
        AreaDataSO[] EveryBuiltInType() {
            var npcs = new WorldFeatureData[] {
                new PlayerSpawnData(definition, new Vector2Int(0, 0), Direction4.Enum.down),
                new NpcData(definition, new Vector2Int(1, 1), Direction4.Enum.down, new List<NpcAddonData> {
                    new SpinAIData(true, 10, 20),
                    new NpcInteractData(new SerializableTestCutscene()),
                }),
                new NpcData(definition, new Vector2Int(2, 2), Direction4.Enum.left, new List<NpcAddonData> {
                    new WanderAIData(true, new RectInt(0, 0, 4, 4), 10, 20),
                }),
                new SpawnZoneData(new RectInt(4, 4, 3, 3), definition, 2, 0, new SpawnSpinAIData(true, 10, 20)),
                new TriggerData(new Vector2Int(0, 6), new Vector2Int(2, 1), new SerializableTestCutscene()),
                new InteractTileData(new Vector2Int(3, 6), Vector2Int.one, new SerializableTestCutscene()),
                new DoorData(new Vector2Int(7, 7), Vector2Int.one, "house", new Vector2Int(1, 0), Direction4.Enum.up),
            };
            var meadow = assets.Area("meadow", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll, npcs);
            var house = assets.Area("house", new RectInt(0, 0, 3, 3), new Vector2Int(100, 0));
            return new[] { meadow, house };
        }

        [Test]
        public void CheckArea_EveryBuiltInType_LoadsAndUnloadsCleanly() {
            var areas = EveryBuiltInType();

            var errors = WorldLoadCheck.CheckArea(areas, "meadow", BuiltIn());

            CollectionAssert.IsEmpty(errors);
        }

        [Test]
        public void UnloadAll_EveryBuiltInType_LeavesOnlyThePlayer() {
            var areas = EveryBuiltInType();
            var world = new WorldInstance();
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), areas, BuiltIn());
            Assert.AreEqual(7, world.featureId2feature.Count);
            Assert.AreEqual(1, world.spawnZones.Count);
            Assert.AreEqual(3, world.triggers.tileCount);
            Assert.AreEqual(1, world.interactions.tileCount);

            var unload = world.GetContext<FeatureUnloadContext>();
            unload.TryGetLoadedArea("meadow", out var meadow);
            meadow.UnloadAll(unload);

            Assert.AreEqual(1, world.featureId2feature.Count);
            Assert.AreEqual(1, world.entityIds.liveCount);
            Assert.IsTrue(world.entityIds.Exists(world.player));
            Assert.AreEqual(0, world.spawnZones.Count);
            Assert.AreEqual(0, world.triggers.tileCount);
            Assert.AreEqual(0, world.interactions.tileCount);
            Assert.AreEqual(0, world.interactions.entities.count);
        }

        [Test]
        public void CheckWorld_EveryBuiltInType_ChecksEveryAreaCleanly() {
            CollectionAssert.IsEmpty(WorldLoadCheck.CheckWorld(EveryBuiltInType(), BuiltIn()));
        }

        [Test]
        public void CheckArea_TwoBadRecords_ReportsBothNamingTheArea() {
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll,
                new TriggerData(Vector2Int.zero, Vector2Int.one, null),
                new NpcData(null, Vector2Int.one, Direction4.Enum.down, new List<NpcAddonData>()));

            var errors = WorldLoadCheck.CheckArea(new[] { area }, "meadow", BuiltIn());

            Assert.AreEqual(2, errors.Count);
            StringAssert.Contains("'meadow'", errors[0]);
            StringAssert.Contains("no cutscene", errors[0]);
            StringAssert.Contains("no entity definition", errors[1]);
        }

        [Test]
        public void CheckArea_MissingRecordClass_ReportsIt() {
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll, new WorldFeatureData[] { null });

            var errors = WorldLoadCheck.CheckArea(new[] { area }, "meadow", BuiltIn());

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("class is missing", errors[0]);
        }

        [Test]
        public void CheckArea_UnregisteredRecordType_ReportsIt() {
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll, new LeakyData());

            var errors = WorldLoadCheck.CheckArea(new[] { area }, "meadow", BuiltIn());

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(nameof(LeakyData), errors[0]);
        }

        [Test]
        public void CheckArea_FeatureThatForgetsItsState_ReportsTheLeftover() {
            var area = assets.Area("meadow", new RectInt(0, 0, 4, 4), Vector2Int.zero, TileBits.EnterAll, new LeakyData { tile = Vector2Int.one });
            var catalogue = BuiltIn();
            catalogue.Register(new LeakyType());

            var errors = WorldLoadCheck.CheckArea(new[] { area }, "meadow", catalogue);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("'meadow'", errors[0]);
            StringAssert.Contains("trigger", errors[0]);
        }

        [Test]
        public void CheckArea_OverlappingAreas_ReportsTheWorldError() {
            var a = assets.Area("a", new RectInt(0, 0, 4, 4), Vector2Int.zero);
            var b = assets.Area("b", new RectInt(2, 2, 4, 4), Vector2Int.zero);

            Assert.AreEqual(1, WorldLoadCheck.CheckArea(new[] { a, b }, "a", BuiltIn()).Count);
        }
    }
}

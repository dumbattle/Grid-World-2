using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class AreaLoadingTests {
        class RequestContext : WorldFunctionContext
                             , IPerm_RequestUnloads { }

        const int Town = 0;
        const int Field = 1;
        static readonly Vector2Int PlayerTile = new Vector2Int(1, 1);
        static readonly Vector2Int VillagerTile = new Vector2Int(5, 5);
        static readonly Vector2Int FarmerTile = new Vector2Int(12, 4);

        TestAssets assets;
        EntityDefinitionSO definition;
        WorldInstance world;
        PhaseExecutionManager phases;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
            definition = assets.Create<EntityDefinitionSO>();
        }

        [TearDown]
        public void TearDown() {
            assets.Dispose();
        }

        NpcData Npc(Vector2Int tile, Direction4.Enum facing = Direction4.Enum.left) {
            return new NpcData(definition, tile, facing, new List<NpcAddonData>());
        }

        // A town with the player spawn and a villager, and a field touching it with a farmer.
        void Start(params WorldFeatureData[] extraTownRecords) {
            var townRecords = new List<WorldFeatureData> {
                new PlayerSpawnData(definition, PlayerTile, Direction4.Enum.down),
                Npc(VillagerTile),
            };
            townRecords.AddRange(extraTownRecords);
            var town = assets.Area("town", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll, townRecords.ToArray());
            var field = assets.Area("field", new RectInt(8, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll, Npc(FarmerTile));

            var catalogue = TestWorld.BuiltInCatalogue();
            world = new WorldInstance();
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), new[] { town, field }, catalogue);
            phases = new PhaseExecutionManager(catalogue);
        }

        void SetActive(int area, bool active) {
            world.GetContext<AreaActivationContext>().SetAreaActive(area, active);
        }

        void Tick(int count = 1) {
            for (int i = 0; i < count; i++) {
                phases.Tick(world);
            }
        }

        EntityID EntityAt(Vector2Int tile) {
            return world.occupancy.Get(tile);
        }

        LoadedArea TownArea() {
            world.GetContext<FeatureLoadContext>().TryGetLoadedArea("town", out var area);
            return area;
        }

        [Test]
        public void Startup_NoAreaActive_LoadsOnlyThePlayer() {
            Start();

            Assert.IsTrue(world.player.IsValid());
            Assert.AreEqual(1, world.entityIds.liveCount);
            Assert.IsFalse(world.areas.IsLoaded(Town));
            Assert.IsFalse(world.areas.IsLoaded(Field));
        }

        [Test]
        public void Tick_AreaActivates_LoadsItsFeatures() {
            Start();
            SetActive(Town, true);

            Tick();

            Assert.IsTrue(world.areas.IsLoaded(Town));
            Assert.IsTrue(EntityAt(VillagerTile).IsValid());
            Assert.IsFalse(world.areas.IsLoaded(Field));
            Assert.IsFalse(EntityAt(FarmerTile).IsValid());
        }

        [Test]
        public void LoadActiveAreas_OutsideATick_LoadsActiveAreas() {
            Start();
            SetActive(Town, true);

            phases.LoadActiveAreas(world);

            Assert.IsTrue(world.areas.IsLoaded(Town));
            Assert.IsTrue(EntityAt(VillagerTile).IsValid());
        }

        [Test]
        public void Tick_AreaDeactivates_UnloadsItsFeaturesButNotThePlayer() {
            Start();
            SetActive(Town, true);
            Tick();
            var villager = EntityAt(VillagerTile);

            SetActive(Town, false);
            Tick();

            Assert.IsFalse(world.areas.IsLoaded(Town));
            Assert.IsFalse(world.entityIds.Exists(villager));
            Assert.IsTrue(world.entityIds.Exists(world.player));
            Assert.AreEqual(1, world.entityIds.liveCount);
        }

        [Test]
        public void Tick_AreaReloads_PutsTheNpcBackOnItsBakedTileAndFacing() {
            Start();
            SetActive(Town, true);
            Tick();
            var before = EntityAt(VillagerTile);
            world.GetContext<CutsceneContext>().Teleport(before, new Vector2Int(6, 6), out _, Direction4.up);

            SetActive(Town, false);
            Tick();
            SetActive(Town, true);
            Tick();

            var after = EntityAt(VillagerTile);
            Assert.IsTrue(after.IsValid());
            Assert.AreNotEqual(before, after);
            Assert.AreSame(Direction4.left, world.components.facing.Get(after));
            Assert.IsFalse(EntityAt(new Vector2Int(6, 6)).IsValid());
        }

        [Test]
        public void Tick_AreaReloads_DoesNotLoadThePlayerSpawnAgain() {
            Start();
            var player = world.player;
            SetActive(Town, true);
            Tick();

            SetActive(Town, false);
            Tick();
            SetActive(Town, true);
            Tick();

            Assert.AreEqual(player, world.player);
            Assert.AreEqual(2, world.entityIds.liveCount);
            Assert.IsFalse(TownArea().TryGetSlot(0, out _));
            Assert.IsTrue(TownArea().TryGetSlot(1, out _));
        }

        [Test]
        public void Tick_DeactivatedAndReactivatedBetweenTicks_KeepsItsFeatures() {
            Start();
            SetActive(Town, true);
            Tick();
            var villager = EntityAt(VillagerTile);

            SetActive(Town, false);
            SetActive(Town, true);
            Tick();

            Assert.IsTrue(world.entityIds.Exists(villager));
        }

        [Test]
        public void Tick_RequestForAFeatureInAnAreaThatUnloads_UnloadsNothingMore() {
            Start();
            SetActive(Town, true);
            Tick();
            TownArea().TryGetSlot(1, out var villager);

            world.GetContext<RequestContext>().RequestUnloadFeature(villager.featureId);
            SetActive(Town, false);
            LogAssert.Expect(LogType.Log, new Regex("isn't loaded"));
            Tick();

            Assert.IsFalse(villager.isLoaded);
        }

        [Test]
        public void Tick_AreaReloads_StartsItsSpawnZoneAfresh() {
            Start(new SpawnZoneData(new RectInt(2, 4, 2, 2), definition, 2, 0, new SpawnSpinAIData(true, 10, 20)));
            SetActive(Town, true);
            Tick(3);
            var before = world.spawnZones[0];

            SetActive(Town, false);
            Tick();
            Assert.AreEqual(0, world.spawnZones.Count);
            Assert.AreEqual(1, world.entityIds.liveCount);

            SetActive(Town, true);
            Tick();
            Assert.AreEqual(1, world.spawnZones.Count);
            Assert.AreNotSame(before, world.spawnZones[0]);
        }

        [Test]
        public void Tick_RecordThrows_LogsItAndLoadsTheRest() {
            Start(new NpcData(null, new Vector2Int(2, 2), Direction4.Enum.down, new List<NpcAddonData>()));
            SetActive(Town, true);

            LogAssert.Expect(LogType.Error, new Regex("area 'town' couldn't load record 2"));
            Tick();

            Assert.IsTrue(world.areas.IsLoaded(Town));
            Assert.IsTrue(EntityAt(VillagerTile).IsValid());
            Assert.IsFalse(TownArea().TryGetSlot(2, out _));
        }

        [Test]
        public void Tick_NpcTileHoldsTheFarmer_LoadsOnTheNearestFreeTile() {
            Start();
            SetActive(Field, true);
            Tick();
            var farmer = EntityAt(FarmerTile);
            world.GetContext<CutsceneContext>().Teleport(farmer, VillagerTile, out _);
            SetActive(Town, true);

            LogAssert.Expect(LogType.Log, new Regex("instead"));
            Tick();

            Assert.AreEqual(farmer, EntityAt(VillagerTile));
            TownArea().TryGetSlot(1, out var villagerFeature);
            villagerFeature.TryGetEntity(out var villager);
            var tile = world.components.tile.Get(villager);
            Assert.AreEqual(1, Mathf.Abs(tile.x - VillagerTile.x) + Mathf.Abs(tile.y - VillagerTile.y));
        }

        [Test]
        public void Tick_PlayerStandsOnAnNpcTile_LoadsTheNpcBesideThem() {
            Start();
            world.GetContext<CutsceneContext>().Teleport(world.player, VillagerTile, out _);
            SetActive(Town, true);

            LogAssert.Expect(LogType.Log, new Regex("instead"));
            Tick();

            Assert.AreEqual(world.player, EntityAt(VillagerTile));
            Assert.AreEqual(2, world.entityIds.liveCount);
        }
    }
}

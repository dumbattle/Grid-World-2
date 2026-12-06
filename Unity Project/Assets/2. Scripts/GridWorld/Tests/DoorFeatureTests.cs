using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class DoorFeatureTests {
        TestAssets assets;
        GameObject gridObject;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
            gridObject = new GameObject("Grid", typeof(Grid));
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.Object.DestroyImmediate(gridObject);
            assets.Dispose();
        }

        static WorldInstance Load(params AreaDataSO[] areas) {
            var world = new WorldInstance();
            var catalogue = new WorldFeatureCatalogue();
            catalogue.Register(new DoorFeatureType());
            catalogue.Register(new TriggerFeatureType());
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), areas, catalogue);
            return world;
        }

        AreaDataSO Town(params WorldFeatureData[] records) {
            return assets.Area("town", new RectInt(0, 0, 8, 8), Vector2Int.zero, TileBits.EnterAll, records);
        }

        AreaDataSO House() {
            return assets.Interior("house", new RectInt(0, 0, 4, 4), new Vector2Int(0, -40));
        }

        static DoorData Door(Vector2Int tile, string area, Vector2Int destination) {
            return new DoorData(tile, Vector2Int.one, area, destination, Direction4.Enum.up);
        }

        static void AssertLoadThrows(string expected, params AreaDataSO[] areas) {
            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(areas);
            });
            StringAssert.Contains("'town'", error.Message);
            StringAssert.Contains(expected, error.Message);
        }

        [Test]
        public void Load_Door_AddsADoorCutsceneAsATrigger() {
            var world = Load(Town(Door(new Vector2Int(2, 2), "house", new Vector2Int(1, 1))), House());

            Assert.IsTrue(world.triggers.TryGet(new Vector2Int(2, 2), out var cutscene));
            var door = (DoorCutscene)cutscene;
            Assert.AreEqual("house", door.destinationArea);
            Assert.AreEqual(new Vector2Int(1, 1), door.destinationTile);
            Assert.AreEqual(Direction4.Enum.up, door.arrivalFacing);
        }

        [Test]
        public void Load_InteriorArea_KeepsItsOffsetForWorldTiles() {
            var world = Load(Town(), House());

            Assert.IsTrue(world.GetContext<CutsceneBuildContext>().TryGetWorldTile("house", new Vector2Int(1, 1), out var tile));
            Assert.AreEqual(new Vector2Int(1, -39), tile);
        }

        [Test]
        public void Load_DoorToUnknownArea_ThrowsNamingArea() {
            AssertLoadThrows("'castle'", Town(Door(Vector2Int.zero, "castle", Vector2Int.zero)), House());
        }

        [Test]
        public void Load_DoorToTileOutsideItsArea_ThrowsNamingArea() {
            AssertLoadThrows("isn't a tile", Town(Door(Vector2Int.zero, "house", new Vector2Int(4, 0))), House());
        }

        [Test]
        public void Load_DoorOnATrigger_ThrowsNamingArea() {
            var trigger = new TriggerData(new Vector2Int(2, 2), Vector2Int.one, new SerializableTestCutscene());

            AssertLoadThrows("already has a trigger", Town(trigger, Door(new Vector2Int(2, 2), "house", Vector2Int.zero)), House());
        }

        [Test]
        public void Load_DoorOutsideBounds_ThrowsNamingArea() {
            AssertLoadThrows("outside the area's bounds", Town(Door(new Vector2Int(8, 0), "house", Vector2Int.zero)), House());
        }

        List<WorldFeatureData> Bake(string destinationArea) {
            var doorObject = new GameObject("Door");
            doorObject.transform.SetParent(gridObject.transform, false);
            doorObject.transform.position = new Vector3(2.5f, 3.5f);

            var door = doorObject.AddComponent<DoorBehaviour>();
            var properties = new SerializedObject(door);
            properties.FindProperty("destinationArea").stringValue = destinationArea;
            properties.FindProperty("destinationTile").vector2IntValue = new Vector2Int(1, 1);
            properties.ApplyModifiedPropertiesWithoutUndo();

            var records = new List<WorldFeatureData>();
            door.Bake(new WorldFeatureBaker("town", gridObject.GetComponent<Grid>(), records));
            return records;
        }

        [Test]
        public void Bake_DoorWithNoDestination_LogsErrorAndAddsNothing() {
            LogAssert.Expect(LogType.Error, new Regex("no destination area"));

            CollectionAssert.IsEmpty(Bake(""));
        }

        [Test]
        public void Bake_Door_RecordsItsTileAndDestination() {
            var records = Bake("house");

            var record = (DoorData)records[0];
            Assert.AreEqual(new RectInt(2, 3, 1, 1), record.tiles);
            Assert.AreEqual("house", record.destinationArea);
            Assert.AreEqual(new Vector2Int(1, 1), record.destinationTile);
            Assert.AreEqual(Direction4.Enum.down, record.arrivalFacing);
        }
    }
}

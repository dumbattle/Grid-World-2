using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class TriggerFeatureTests {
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

        static WorldInstance Load(AreaDataSO area) {
            var world = new WorldInstance();
            var catalogue = new WorldFeatureCatalogue();
            catalogue.Register(new TriggerFeatureType());
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), world.GetContext<FeatureLoadContext>(), new[] { area }, catalogue);
            return world;
        }

        AreaDataSO Area(params WorldFeatureData[] records) {
            return assets.Area("meadow", new RectInt(0, 0, 4, 4), new Vector2Int(100, 50), TileBits.EnterAll, records);
        }

        static void AssertLoadThrows(AreaDataSO area, string expected) {
            var error = Assert.Throws<InvalidOperationException>(() => {
                Load(area);
            });
            StringAssert.Contains("'meadow'", error.Message);
            StringAssert.Contains(expected, error.Message);
        }

        List<WorldFeatureData> Bake(Vector2Int tile, Vector2Int size, ICutscene cutscene) {
            var featureObject = new GameObject("Trigger");
            featureObject.transform.SetParent(gridObject.transform, false);
            featureObject.transform.position = new Vector3(tile.x + 0.5f, tile.y + 0.5f);

            var feature = featureObject.AddComponent<TriggerBehaviour>();
            var properties = new SerializedObject(feature);
            properties.FindProperty("size").vector2IntValue = size;
            properties.FindProperty("cutscene").managedReferenceValue = cutscene;
            properties.ApplyModifiedPropertiesWithoutUndo();

            var records = new List<WorldFeatureData>();
            feature.Bake(new WorldFeatureBaker("meadow", gridObject.GetComponent<Grid>(), records));
            return records;
        }

        [Test]
        public void Load_TwoByOneTrigger_AddsTheCutsceneToBothWorldTiles() {
            var cutscene = new SerializableTestCutscene("door");
            var world = Load(Area(new TriggerData(new Vector2Int(1, 1), new Vector2Int(2, 1), cutscene)));

            Assert.IsTrue(world.triggers.TryGet(new Vector2Int(101, 51), out var left));
            Assert.IsTrue(world.triggers.TryGet(new Vector2Int(102, 51), out var right));
            Assert.AreSame(cutscene, left);
            Assert.AreSame(cutscene, right);
            Assert.AreEqual(2, world.triggers.tileCount);
        }

        [Test]
        public void RequestUnloadFeature_Trigger_RemovesItsTilesAndEmptiesItsSlot() {
            var world = Load(Area(new TriggerData(new Vector2Int(1, 1), new Vector2Int(2, 1), new SerializableTestCutscene())));
            var feature = FindOnly<TriggerFeature>(world);

            world.GetContext<CutsceneContext>().RequestUnloadFeature(feature.featureId);
            new FeatureLifecycleSystem().RunDespawnPhase(world.GetContext<FeatureUnloadContext>());

            Assert.IsFalse(feature.isLoaded);
            Assert.IsFalse(world.triggers.TryGet(new Vector2Int(101, 51), out _));
            Assert.AreEqual(0, world.triggers.tileCount);
            world.areaId2loadedArea["meadow"].TryGetSlot(0, out var slot);
            Assert.IsNull(slot);
        }

        static T FindOnly<T>(WorldInstance world) where T : LoadedFeature {
            T found = null;
            foreach (var feature in world.featureId2feature.Values) {
                if (feature is T match) {
                    Assert.IsNull(found, $"More than one {typeof(T).Name} is loaded.");
                    found = match;
                }
            }
            Assert.IsNotNull(found, $"No {typeof(T).Name} is loaded.");
            return found;
        }

        [Test]
        public void Load_TwoTriggersOverlap_ThrowsNamingArea() {
            var first = new TriggerData(new Vector2Int(0, 0), new Vector2Int(2, 2), new SerializableTestCutscene());
            var second = new TriggerData(new Vector2Int(1, 1), Vector2Int.one, new SerializableTestCutscene());

            AssertLoadThrows(Area(first, second), "already has a trigger");
        }

        [Test]
        public void Load_TriggerReachesOutsideBounds_ThrowsNamingArea() {
            var record = new TriggerData(new Vector2Int(3, 0), new Vector2Int(2, 1), new SerializableTestCutscene());

            AssertLoadThrows(Area(record), "outside the area's bounds");
        }

        [Test]
        public void Load_TriggerWithNoCutscene_ThrowsNamingArea() {
            var record = new TriggerData(Vector2Int.zero, Vector2Int.one, null);

            AssertLoadThrows(Area(record), "no cutscene");
        }

        [Test]
        public void Bake_TriggerWithNoCutscene_LogsErrorAndAddsNothing() {
            LogAssert.Expect(LogType.Error, new Regex("no cutscene"));

            CollectionAssert.IsEmpty(Bake(Vector2Int.zero, Vector2Int.one, null));
        }

        [Test]
        public void Bake_Trigger_RecordsItsTilesAndACopyOfItsCutscene() {
            var original = new SerializableTestCutscene("door");

            var records = Bake(new Vector2Int(2, 3), new Vector2Int(2, 1), original);

            var record = (TriggerData)records[0];
            Assert.AreEqual(new RectInt(2, 3, 2, 1), record.tiles);
            Assert.AreNotSame(original, record.cutscene);
            Assert.AreEqual("door", ((SerializableTestCutscene)record.cutscene).value);
        }
    }
}

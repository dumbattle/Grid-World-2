using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GridWorld.Tests {
    public class MapSpecChecksTests {
        AreaDataSO data;

        [TearDown]
        public void TearDown() {
            if (data != null) {
                Object.DestroyImmediate(data);
            }
        }

        AreaDataSO Area(RectInt localBounds, Vector2Int offset, bool interior) {
            data = ScriptableObject.CreateInstance<AreaDataSO>();
            data.SetBakedData("TEST_house", "", localBounds, offset, new ushort[localBounds.width * localBounds.height], new List<WorldFeatureData>(), interior);
            return data;
        }

        static MapSpec Spec(RectInt bounds, bool interior) {
            return new MapSpec { source = "house.txt", id = "TEST_house", bounds = bounds, interior = interior };
        }

        [Test]
        public void FindMismatches_InteriorWithLocalBounds_HasNoErrors() {
            var area = Area(new RectInt(0, 0, 10, 8), new Vector2Int(0, -100), true);

            var errors = MapSpecChecks.FindMismatches(Spec(new RectInt(0, 0, 10, 8), true), area);

            CollectionAssert.IsEmpty(errors);
        }

        [Test]
        public void FindMismatches_InteriorWithWorldBounds_ReportsBounds() {
            var area = Area(new RectInt(0, 0, 10, 8), new Vector2Int(0, -100), true);

            var errors = MapSpecChecks.FindMismatches(Spec(new RectInt(0, -100, 10, 8), true), area);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("bounds", errors[0]);
        }

        [Test]
        public void FindMismatches_InteriorFlagMissing_ReportsIt() {
            var area = Area(new RectInt(0, 0, 10, 8), new Vector2Int(0, -100), true);

            var errors = MapSpecChecks.FindMismatches(Spec(new RectInt(0, 0, 10, 8), false), area);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("interior", errors[0]);
        }

        [Test]
        public void FindMismatches_OutdoorSaysInterior_ReportsIt() {
            var area = Area(new RectInt(4, 4, 10, 8), Vector2Int.zero, false);

            var errors = MapSpecChecks.FindMismatches(Spec(new RectInt(4, 4, 10, 8), true), area);

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("interior", errors[0]);
        }
    }
}

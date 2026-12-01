using System;
using NUnit.Framework;
using UnityEngine;

namespace GridWorld.Tests {
    public class InteriorLayoutTests {
        const int Gap = 5;
        TestAssets assets;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
        }

        [TearDown]
        public void TearDown() {
            assets.Dispose();
        }

        static RectInt Placed(AreaDataSO area, Vector2Int offset) {
            return new RectInt(area.localBounds.position + offset, area.localBounds.size);
        }

        [Test]
        public void Compute_OneInterior_PlacesItAGapBelowTheOutdoorAreas() {
            var town = assets.Area("town", new RectInt(-10, 2, 20, 10), Vector2Int.zero);
            var house = assets.Interior("house", new RectInt(0, 0, 6, 4));

            var offsets = InteriorLayout.Compute(new[] { town, house }, Gap);

            Assert.AreEqual(new RectInt(-10, 2 - Gap - 4, 6, 4), Placed(house, offsets[1]));
        }

        [Test]
        public void Compute_OutdoorAreas_KeepTheirOffsets() {
            var town = assets.Area("town", new RectInt(0, 0, 4, 4), new Vector2Int(3, 7));
            var house = assets.Interior("house", new RectInt(0, 0, 2, 2));

            var offsets = InteriorLayout.Compute(new[] { town, house }, Gap);

            Assert.AreEqual(new Vector2Int(3, 7), offsets[0]);
        }

        [Test]
        public void Compute_TwoInteriors_SortsThemByIdWithAGapBetween() {
            var town = assets.Area("town", new RectInt(0, 0, 4, 4), Vector2Int.zero);
            var shop = assets.Interior("shop", new RectInt(0, 0, 3, 3));
            var cave = assets.Interior("cave", new RectInt(0, 0, 8, 6));

            var offsets = InteriorLayout.Compute(new[] { shop, town, cave }, Gap);

            var cavePlaced = Placed(cave, offsets[2]);
            var shopPlaced = Placed(shop, offsets[0]);
            Assert.AreEqual(0, cavePlaced.xMin);
            Assert.AreEqual(cavePlaced.xMax + Gap, shopPlaced.xMin);
            // Their top edges line up.
            Assert.AreEqual(-Gap, cavePlaced.yMax);
            Assert.AreEqual(-Gap, shopPlaced.yMax);
        }

        [Test]
        public void Compute_InteriorsFarFromEverything_DoNotOverlapOrTouch() {
            var town = assets.Area("town", new RectInt(0, 0, 10, 10), Vector2Int.zero);
            var a = assets.Interior("a", new RectInt(0, 0, 4, 9));
            var b = assets.Interior("b", new RectInt(0, 0, 7, 2));
            var areas = new[] { town, a, b };

            var offsets = InteriorLayout.Compute(areas, Gap);

            var placed = new[] { town.worldBounds, Placed(a, offsets[1]), Placed(b, offsets[2]) };
            for (int i = 0; i < placed.Length; i++) {
                for (int j = i + 1; j < placed.Length; j++) {
                    var grown = new RectInt(placed[i].xMin - 1, placed[i].yMin - 1, placed[i].width + 2, placed[i].height + 2);
                    Assert.IsFalse(grown.Overlaps(placed[j]), $"{placed[i]} touches {placed[j]}.");
                }
            }
        }

        [Test]
        public void Compute_InteriorNotAuthoredAtOrigin_PlacesItsBounds() {
            var town = assets.Area("town", new RectInt(0, 0, 4, 4), Vector2Int.zero);
            var house = assets.Interior("house", new RectInt(3, -2, 5, 5));

            var offsets = InteriorLayout.Compute(new[] { town, house }, Gap);

            Assert.AreEqual(new RectInt(0, -Gap - 5, 5, 5), Placed(house, offsets[1]));
        }

        [Test]
        public void Compute_NoOutdoorAreas_PlacesInteriorsBelowTheOrigin() {
            var house = assets.Interior("house", new RectInt(0, 0, 4, 3));

            var offsets = InteriorLayout.Compute(new[] { house }, Gap);

            Assert.AreEqual(new RectInt(0, -Gap - 3, 4, 3), Placed(house, offsets[0]));
        }

        [Test]
        public void Compute_SameAreasInAnotherOrder_GivesTheSameOffsets() {
            var town = assets.Area("town", new RectInt(0, 0, 4, 4), Vector2Int.zero);
            var a = assets.Interior("a", new RectInt(0, 0, 4, 4));
            var b = assets.Interior("b", new RectInt(0, 0, 3, 3));

            var first = InteriorLayout.Compute(new[] { town, a, b }, Gap);
            var second = InteriorLayout.Compute(new[] { b, a, town }, Gap);

            Assert.AreEqual(first[1], second[1]);
            Assert.AreEqual(first[2], second[0]);
        }

        [Test]
        public void Compute_ZeroGap_Throws() {
            Assert.Throws<ArgumentOutOfRangeException>(() => {
                InteriorLayout.Compute(new AreaDataSO[0], 0);
            });
        }

        [Test]
        public void GapFor_NoSettings_UsesTheDefaults() {
            Assert.AreEqual(15 + 8, InteriorLayout.GapFor(null));
        }
    }
}

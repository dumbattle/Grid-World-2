using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class DoorTests {
        // An interior authored at (0,0), placed at (100,50).
        static readonly Vector2Int HouseOffset = new Vector2Int(100, 50);
        static readonly RectInt HouseLocalBounds = new RectInt(0, 0, 6, 4);

        TestWorld test;
        EntityID player;
        ScreenFadeUIContext ui;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            player = test.SpawnPlayer(Vector2Int.zero, Direction4.right);
            ui = test.world.GetContext<ScreenFadeUIContext>();

            var bounds = new RectInt(HouseLocalBounds.position + HouseOffset, HouseLocalBounds.size);
            var tiles = new ushort[bounds.width * bounds.height];
            for (int i = 0; i < tiles.Length; i++) {
                tiles[i] = TileBits.EnterAll;
            }
            test.world.GetContext<WorldSetupContext>().AddArea("house", new AreaTiles(bounds, tiles), HouseOffset);
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        bool TryGetWorldTile(string areaId, Vector2Int localTile, out Vector2Int worldTile) {
            return test.world.GetContext<CutsceneBuildContext>().TryGetWorldTile(areaId, localTile, out worldTile);
        }

        void TickFinishingFades(int ticks) {
            for (int i = 0; i < ticks; i++) {
                test.Tick();
                if (ui.IsFadePending()) {
                    ui.MarkFadeReached();
                }
            }
        }

        // --- TryGetWorldTile ---

        [Test]
        public void TryGetWorldTile_InteriorTile_AddsItsOffset() {
            Assert.IsTrue(TryGetWorldTile("house", new Vector2Int(2, 1), out var tile));
            Assert.AreEqual(new Vector2Int(102, 51), tile);
        }

        [Test]
        public void TryGetWorldTile_OutdoorTile_ReturnsTheSameTile() {
            Assert.IsTrue(TryGetWorldTile("test", new Vector2Int(-3, 4), out var tile));
            Assert.AreEqual(new Vector2Int(-3, 4), tile);
        }

        [Test]
        public void TryGetWorldTile_UnknownArea_ReturnsFalse() {
            Assert.IsFalse(TryGetWorldTile("castle", Vector2Int.zero, out _));
        }

        [Test]
        public void TryGetWorldTile_TileOutsideTheArea_ReturnsFalse() {
            Assert.IsFalse(TryGetWorldTile("house", new Vector2Int(6, 0), out _));
        }

        // --- DoorCutscene ---

        [Test]
        public void DoorCutscene_PlayerStepsOntoDoor_ArrivesFacingTheWayGivenWithTheFadeReleased() {
            test.AddTrigger(new RectInt(1, 0, 1, 1), new DoorCutscene("house", new Vector2Int(2, 1), Direction4.Enum.up));
            test.Request(player, Direction4.right);

            TickFinishingFades(40);

            Assert.AreEqual(new Vector2Int(102, 51), test.TileOf(player));
            Assert.AreEqual(Direction4.up, test.FacingOf(player));
            Assert.IsFalse(test.IsLocked(player));
            Assert.IsFalse(test.world.screenFade.isHeld);
            Assert.AreEqual(ScreenFadeTarget.Clear, test.world.screenFade.target);
        }

        [Test]
        public void DoorCutscene_FadeOutNotReached_DoesNotTeleportYet() {
            test.RequestCutscene(new DoorCutscene("house", new Vector2Int(2, 1), Direction4.Enum.up));

            test.Tick(10);

            Assert.AreEqual(Vector2Int.zero, test.TileOf(player));
            Assert.AreEqual(ScreenFadeTarget.Black, test.world.screenFade.target);
        }

        [Test]
        public void DoorCutscene_UnknownArea_DoesNotStart() {
            test.RequestCutscene(new DoorCutscene("castle", Vector2Int.zero, Direction4.Enum.up));

            LogAssert.Expect(LogType.Error, new Regex("castle"));
            test.Tick();

            Assert.AreEqual(0, test.world.runningCutscenes.Count);
            Assert.IsFalse(test.world.screenFade.isHeld);
        }
    }
}

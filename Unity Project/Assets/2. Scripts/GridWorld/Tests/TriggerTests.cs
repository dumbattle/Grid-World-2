using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LPE;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GridWorld.Tests {
    public class TriggerTests {
        TestWorld test;
        EntityID player;
        int builds;

        [SetUp]
        public void SetUp() {
            test = new TestWorld();
            player = test.SpawnPlayer(Vector2Int.zero, Direction4.right);
            builds = 0;
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        // Counts its builds and holds the player for a while.
        ICutscene HoldingCutscene() {
            return new LambdaCutscene((ctx, b) => {
                builds++;
                b.Lock(player);
                b.Wait(30);
            });
        }

        // Counts its builds and locks nothing, so the player keeps walking.
        ICutscene PassingCutscene() {
            return new LambdaCutscene((ctx, b) => {
                builds++;
                b.Wait(1);
            });
        }

        void AddTrigger(Vector2Int tile, ICutscene cutscene) {
            test.AddTrigger(new RectInt(tile, Vector2Int.one), cutscene);
        }

        // --- Steps completed ---

        [Test]
        public void Tick_StepFinishes_RecordsItOnceOnTheTickItFinishes() {
            var npc = test.Spawn(new Vector2Int(3, 3), Direction4.right);
            test.Request(npc, Direction4.right);

            test.Tick(15);
            CollectionAssert.IsEmpty(test.world.stepsCompleted);

            test.Tick();
            Assert.AreEqual(1, test.world.stepsCompleted.Count);
            var step = test.world.stepsCompleted[0];
            Assert.AreEqual(npc, step.entity);
            Assert.AreEqual(new Vector2Int(3, 3), step.from);
            Assert.AreEqual(new Vector2Int(4, 3), step.to);

            test.Tick();
            CollectionAssert.IsEmpty(test.world.stepsCompleted);
        }

        [Test]
        public void Tick_OneTickStep_RecordsItOnTheTickItStarts() {
            var definition = new SerializedObject(test.definition);
            definition.FindProperty("walkTicksPerTile").intValue = 1;
            definition.ApplyModifiedPropertiesWithoutUndo();
            var npc = test.Spawn(new Vector2Int(3, 3), Direction4.right);
            test.Request(npc, Direction4.right);

            test.Tick();

            Assert.AreEqual(1, test.world.stepsCompleted.Count);
            Assert.AreEqual(new Vector2Int(4, 3), test.world.stepsCompleted[0].to);
        }

        [Test]
        public void Tick_TurnOnly_RecordsNothing() {
            test.Request(player, Direction4.up, turnOnly: true);

            test.Tick(2);

            CollectionAssert.IsEmpty(test.world.stepsCompleted);
        }

        // --- Triggers ---

        [Test]
        public void Tick_PlayerLandsOnTrigger_StartsItsCutsceneOnTheNextTick() {
            AddTrigger(Vector2Int.right, HoldingCutscene());
            test.Request(player, Direction4.right);

            test.Tick(16);
            Assert.AreEqual(0, builds);
            Assert.IsFalse(test.IsLocked(player));

            test.Tick();
            Assert.AreEqual(1, builds);
            Assert.IsTrue(test.IsLocked(player));
        }

        [Test]
        public void Tick_DirectionHeldOntoTrigger_StopsOnTheTrigger() {
            AddTrigger(Vector2Int.right, HoldingCutscene());
            test.world.input.SetDirectionHeld(Direction4.right, true);

            test.Tick(30);

            Assert.AreEqual(1, builds);
            Assert.AreEqual(Vector2Int.right, test.TileOf(player));
            Assert.AreEqual(StepState.Idle, test.StepOf(player).state);
        }

        [Test]
        public void Tick_PlayerPassesTwoTriggerTiles_FiresOnEachLanding() {
            test.AddTrigger(new RectInt(1, 0, 2, 1), PassingCutscene());
            test.world.input.SetDirectionHeld(Direction4.right, true);

            // Lands on (1,0) on tick 16 and (2,0) on tick 32. Each fires on the tick after.
            test.Tick(17);
            Assert.AreEqual(1, builds);

            test.Tick(16);
            Assert.AreEqual(2, builds);
        }

        [Test]
        public void Tick_LockedPlayerWalksOntoTrigger_DoesNotFire() {
            AddTrigger(Vector2Int.right, HoldingCutscene());
            test.RequestCutscene(new LambdaCutscene((ctx, b) => {
                b.Walk(player, Direction4.right, 1);
            }));

            test.Tick(40);

            Assert.AreEqual(Vector2Int.right, test.TileOf(player));
            Assert.AreEqual(0, builds);
        }

        [Test]
        public void Tick_NpcLandsOnTrigger_DoesNotFire() {
            var npc = test.Spawn(new Vector2Int(0, 2), Direction4.right);
            AddTrigger(new Vector2Int(1, 2), HoldingCutscene());
            test.Request(npc, Direction4.right);

            test.Tick(20);

            Assert.AreEqual(new Vector2Int(1, 2), test.TileOf(npc));
            Assert.AreEqual(0, builds);
        }

        [Test]
        public void Tick_StandingOnTrigger_DoesNotFireAgain() {
            AddTrigger(Vector2Int.right, PassingCutscene());
            test.Request(player, Direction4.right);

            test.Tick(60);

            Assert.AreEqual(1, builds);
        }

        [Test]
        public void TryAddTriggers_TileAlreadyHasOne_AddsNothingAndReturnsClash() {
            AddTrigger(new Vector2Int(2, 0), PassingCutscene());
            var setup = test.world.GetContext<FeatureLoadContext>();

            bool added = setup.TryAddTriggers(new RectInt(1, 0, 2, 1), PassingCutscene(), out var clash);

            Assert.IsFalse(added);
            Assert.AreEqual(new Vector2Int(2, 0), clash);
            Assert.AreEqual(1, test.world.triggers.tileCount);
        }
    }
}

using System;
using NUnit.Framework;

namespace GridWorld.Tests {
    public class ProgressConditionTests {
        class ReadContext : WorldFunctionContext, IPerm_ReadProgress { }
        class AdvanceContext : WorldFunctionContext, IPerm_AdvanceProgress { }

        TestAssets assets;
        WorldInstance world;
        ReadContext read;
        ProgressKeySO metElder;
        ProgressKeySO battlesWon;

        [SetUp]
        public void SetUp() {
            assets = new TestAssets();
            world = new WorldInstance();
            read = world.GetContext<ReadContext>();
            metElder = assets.ProgressKey("met_elder");
            battlesWon = assets.ProgressKey("battles_won");
        }

        [TearDown]
        public void TearDown() {
            assets.Dispose();
        }

        void Advance(ProgressKeySO key, int amount) {
            world.GetContext<AdvanceContext>().AdvanceProgress(key, amount);
        }

        // --- Holds ---

        [Test]
        public void AtLeast_BelowAtAndAbove_HoldsFromN() {
            var condition = new ProgressAtLeast(battlesWon, 2);

            Advance(battlesWon, 1);
            Assert.IsFalse(condition.Holds(read));
            Advance(battlesWon, 1);
            Assert.IsTrue(condition.Holds(read));
            Advance(battlesWon, 1);
            Assert.IsTrue(condition.Holds(read));
        }

        [Test]
        public void AtLeast_DefaultN_HoldsOnceTheFlagIsSet() {
            var condition = new ProgressAtLeast(metElder);

            Assert.IsFalse(condition.Holds(read));
            Advance(metElder, 1);
            Assert.IsTrue(condition.Holds(read));
        }

        [Test]
        public void AtLeast_Zero_HoldsForAKeyNeverSet() {
            Assert.IsTrue(new ProgressAtLeast(metElder, 0).Holds(read));
        }

        [Test]
        public void Not_FlipsItsCondition() {
            var condition = new ProgressNot(new ProgressAtLeast(metElder));

            Assert.IsTrue(condition.Holds(read));
            Advance(metElder, 1);
            Assert.IsFalse(condition.Holds(read));
        }

        [Test]
        public void All_OneFails_DoesNotHold() {
            Advance(metElder, 1);
            var condition = new ProgressAll(new ProgressAtLeast(metElder), new ProgressAtLeast(battlesWon));

            Assert.IsFalse(condition.Holds(read));
            Advance(battlesWon, 1);
            Assert.IsTrue(condition.Holds(read));
        }

        [Test]
        public void Any_OneHolds_Holds() {
            var condition = new ProgressAny(new ProgressAtLeast(metElder), new ProgressAtLeast(battlesWon));

            Assert.IsFalse(condition.Holds(read));
            Advance(battlesWon, 1);
            Assert.IsTrue(condition.Holds(read));
        }

        [Test]
        public void Nested_AnyOfAllAndNot_CombinesThem() {
            // Met the elder and won a battle, or hasn't met the elder at all.
            var condition = new ProgressAny(
                new ProgressAll(new ProgressAtLeast(metElder), new ProgressAtLeast(battlesWon)),
                new ProgressNot(new ProgressAtLeast(metElder)));

            Assert.IsTrue(condition.Holds(read));
            Advance(metElder, 1);
            Assert.IsFalse(condition.Holds(read));
            Advance(battlesWon, 1);
            Assert.IsTrue(condition.Holds(read));
        }

        [Test]
        public void Holds_NullKey_Throws() {
            Assert.Throws<ArgumentNullException>(() => new ProgressAtLeast(null).Holds(read));
        }

        // --- FindError ---

        [Test]
        public void FindError_GoodNestedCondition_IsNull() {
            var condition = new ProgressAll(new ProgressNot(new ProgressAtLeast(metElder)), new ProgressAny(new ProgressAtLeast(battlesWon, 3)));

            Assert.IsNull(condition.FindError());
        }

        [Test]
        public void FindError_NullKey_ReportsIt() {
            StringAssert.Contains("no progress key", new ProgressAtLeast(null).FindError());
        }

        [Test]
        public void FindError_BadlyFormedKeyId_NamesTheKey() {
            var key = assets.ProgressKey("met elder");

            StringAssert.Contains("'TEST_met elder' has a bad ID", new ProgressAtLeast(key).FindError());
        }

        [Test]
        public void FindError_NegativeN_ReportsIt() {
            StringAssert.Contains("not -1", new ProgressAtLeast(metElder, -1).FindError());
        }

        [Test]
        public void FindError_EmptyNot_ReportsIt() {
            StringAssert.Contains("empty", new ProgressNot().FindError());
        }

        [Test]
        public void FindError_EmptyAllAndAny_ReportThem() {
            StringAssert.Contains("All condition has no conditions", new ProgressAll().FindError());
            StringAssert.Contains("Any condition has no conditions", new ProgressAny().FindError());
        }

        [Test]
        public void FindError_NullChildInList_ReportsIt() {
            StringAssert.Contains("empty", new ProgressAny(new ProgressAtLeast(metElder), null).FindError());
        }

        [Test]
        public void FindError_BadConditionDeepInside_ReportsIt() {
            var condition = new ProgressAll(new ProgressAtLeast(metElder), new ProgressNot(new ProgressAny(new ProgressAtLeast(battlesWon, -2))));

            StringAssert.Contains("not -2", condition.FindError());
        }

        // --- Key checks ---

        [Test]
        public void FindProblems_IdsDifferingByCase_ReportsThemShared() {
            var other = assets.ProgressKey("MET_ELDER");

            var problems = ProgressKeyChecks.FindProblems(new[] { metElder, battlesWon, other });

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("'TEST_met_elder', 'TEST_MET_ELDER'", problems[0]);
        }

        [Test]
        public void FindProblems_EmptyId_ReportsIt() {
            var empty = assets.ProgressKey("");

            var problems = ProgressKeyChecks.FindProblems(new[] { metElder, empty });

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("bad ID", problems[0]);
        }

        [Test]
        public void FindProblems_UniqueIds_IsEmpty() {
            CollectionAssert.IsEmpty(ProgressKeyChecks.FindProblems(new[] { metElder, battlesWon }));
        }

        [Test]
        public void FindProblem_SharedId_NamesTheOtherKey() {
            var other = assets.ProgressKey("met_elder");
            var keys = new[] { metElder, battlesWon, other };

            StringAssert.Contains("'TEST_met_elder'", ProgressKeyChecks.FindProblem(other, keys));
            Assert.IsNull(ProgressKeyChecks.FindProblem(battlesWon, keys));
        }
    }
}

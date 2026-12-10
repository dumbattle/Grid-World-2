using GridWorld;
using NUnit.Framework;

namespace Demo.Tests {
    public class ProgressIsTests {
        class ReadContext : WorldFunctionContext, IPerm_ReadProgress { }

        DemoTestWorld test;
        ProgressKeySO wood;

        [SetUp]
        public void SetUp() {
            test = new DemoTestWorld();
            wood = test.ProgressKey("wood");
        }

        [TearDown]
        public void TearDown() {
            test.Dispose();
        }

        bool Holds(ProgressCondition condition) {
            return condition.Holds(test.world.GetContext<ReadContext>());
        }

        [Test]
        public void Holds_BelowAtAndAbove_HoldsOnlyAtN() {
            var condition = new ProgressIs(wood, 2);

            test.SetProgress(wood, 1);
            Assert.IsFalse(Holds(condition));
            test.SetProgress(wood, 2);
            Assert.IsTrue(Holds(condition));
            test.SetProgress(wood, 3);
            Assert.IsFalse(Holds(condition));
        }

        [Test]
        public void Holds_ZeroOnAKeyNeverSet_Holds() {
            Assert.IsTrue(Holds(new ProgressIs(wood, 0)));
        }

        [Test]
        public void FindError_Valid_IsNull() {
            Assert.IsNull(new ProgressIs(wood, 1).FindError());
        }

        [Test]
        public void FindError_NoKey_SaysSo() {
            StringAssert.Contains("no progress key", new ProgressIs(null, 1).FindError());
        }

        [Test]
        public void FindError_Negative_SaysSo() {
            StringAssert.Contains("0 or more", new ProgressIs(wood, -1).FindError());
        }

        [Test]
        public void FindError_InsideNot_IsReported() {
            Assert.IsNotNull(new ProgressNot(new ProgressIs(null, 1)).FindError());
        }
    }
}

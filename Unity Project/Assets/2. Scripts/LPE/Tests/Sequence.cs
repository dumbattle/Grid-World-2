using NUnit.Framework;
using System.Diagnostics;

public class Sequence {
    [Test]
    public void Test1() {
        string output = "";
        var s = new LambdaSequence(() => output += "A")
           .Then(new LambdaSequence(() => output += "B"))
           .Then(new LambdaSequence(() => output += "C"))
           .Then(new LambdaSequence(() => output += "D"))
           .Then(new LambdaSequence(() => output += "E"))
           .Then(new LambdaSequence(() => output += "F"))
           .Then(new LambdaSequence(() => output += "G"));


        while (true) {
            s.Next();       // call next before checking done
            if (s.Done()) { // Allow at least 1 guarenteed call to Next 
                break;    // Further calls to Next() may break sequence
            }
        }
        s.OnComplete();     // Clears all data, possibly returns sequences to object pools
        s = null;           // Sequence may be reused elsewhere, cl
        Assert.IsTrue(output == "ABCDEFG");
    }
}

public class SequenceFastForward {
    // Waits until released, so Next() alone never finishes it
    class WaitSequence : ISequence {
        public bool released;
        public void Next() { }
        public bool Done() { return released; }
        public void OnComplete() { }
    }

    // Finishes after a set number of Next() calls, using the default FastForward()
    class CountSequence : ISequence {
        public int remaining;
        public int calls;
        public CountSequence(int count) { remaining = count; }
        public void Next() { calls++; remaining--; }
        public bool Done() { return remaining <= 0; }
        public void OnComplete() { }
    }

    class OverrideSequence : ISequence {
        public bool done;
        public void Next() { }
        public bool Done() { return done; }
        public void OnComplete() { }
        public void FastForward() { done = true; }
    }

    class TestBranch : BranchSequence {
        bool value;
        public TestBranch(bool value, ISequence a, ISequence b) {
            this.value = value;
            Init(a, b);
        }
        protected override bool CheckBranch() { return value; }
    }

    class TestContext : ContexSequence {
        public string log = "";
        public TestContext(ISequence inner) { Init(inner); }
        protected override void BeforeStart() { log += "<"; }
        protected override void AfterEnd() { log += ">"; }
    }

    [Test]
    public void Queue_FastForward_RunsEveryStepInOrder() {
        string output = "";
        var s = new LambdaSequence(() => output += "A")
           .Then(PauseFramesSequence.Get(100))
           .Then(new LambdaSequence(() => output += "B"))
           .Then(new LambdaSequence(() => output += "C"), true);

        s.FastForward();

        Assert.AreEqual("ABC", output);
        Assert.IsTrue(s.Done());
        s.OnComplete();
    }

    [Test]
    public void Queue_FastForwardPartWay_RunsOnlyTheRest() {
        string output = "";
        var s = new LambdaSequence(() => output += "A")
           .Then(PauseFramesSequence.Get(100))
           .Then(new LambdaSequence(() => output += "B"));

        s.Next();
        s.Next();
        s.FastForward();

        Assert.AreEqual("AB", output);
        Assert.IsTrue(s.Done());
        s.OnComplete();
    }

    [Test]
    public void Parallel_FastForward_FinishesEveryBranch() {
        var a = new OverrideSequence();
        var s = ParallelSequence.Get(a, PauseFramesSequence.Get(100));

        s.FastForward();

        Assert.IsTrue(a.done);
        Assert.IsTrue(s.Done());
        s.OnComplete();
    }

    [Test]
    public void Branch_FastForward_FinishesOnlyTheChosenBranch() {
        var a = new OverrideSequence();
        var b = new OverrideSequence();
        var s = new TestBranch(false, a, b);

        s.FastForward();

        Assert.IsFalse(a.done);
        Assert.IsTrue(b.done);
        Assert.IsTrue(s.Done());
    }

    [Test]
    public void Context_FastForward_RunsStartAndEndOnce() {
        var s = new TestContext(PauseFramesSequence.Get(100));

        s.Next();
        s.FastForward();

        Assert.AreEqual("<>", s.log);
        Assert.IsTrue(s.Done());
    }

    [Test]
    public void Reused_FastForward_PassesToTheInnerSequence() {
        var inner = new OverrideSequence();
        var s = inner.Reuse();

        s.FastForward();

        Assert.IsTrue(inner.done);
        Assert.IsTrue(s.Done());
    }

    [Test]
    public void Default_FastForward_CallsNextUntilDone() {
        var s = new CountSequence(5);

        ((ISequence)s).FastForward();

        Assert.AreEqual(5, s.calls);
        Assert.IsTrue(s.Done());
    }

    [Test]
    public void Default_FastForward_CallsNextOnceForASequenceAlreadyReportingDone() {
        var s = new CountSequence(0);

        ((ISequence)s).FastForward();

        Assert.AreEqual(1, s.calls);
    }

    [Test]
    public void Default_FastForward_NeverDone_StopsAtTheLimitAndLogs() {
        var s = new WaitSequence();

        UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("WaitSequence didn't finish fast forwarding"));
        ((ISequence)s).FastForward();

        Assert.IsFalse(s.Done());
    }
}

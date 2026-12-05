using LPE;

namespace GridWorld {
    // Sets the fade's target on its first tick, then waits. Done on the first tick after the fade UI
    // reports the screen got there.
    sealed class FadeSequence : ISequence {
        readonly CutsceneContext ctx;
        readonly ScreenFadeTarget target;
        bool started;
        bool done;

        public FadeSequence(CutsceneContext ctx, ScreenFadeTarget target) {
            this.ctx = ctx;
            this.target = target;
        }

        public void Next() {
            if (done) {
                return;
            }
            if (!started) {
                ctx.SetFadeTarget(target);
                started = true;
                return;
            }
            if (ctx.IsFadeReached()) {
                done = true;
            }
        }

        public void FastForward() {
            if (done) {
                return;
            }
            ctx.SnapFadeTarget(target);
            started = true;
            done = true;
        }

        public bool Done() {
            return done;
        }

        public void OnComplete() { }
    }
}

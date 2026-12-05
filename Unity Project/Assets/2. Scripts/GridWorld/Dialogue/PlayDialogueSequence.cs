using LPE;

namespace GridWorld {
    // Posts the dialogue on its first tick, then waits. Done on the first tick after the text box
    // reports it finished.
    sealed class PlayDialogueSequence : ISequence {
        readonly CutsceneContext ctx;
        readonly DialogueRequest request;
        bool posted;
        bool done;

        public PlayDialogueSequence(CutsceneContext ctx, DialogueRequest request) {
            this.ctx = ctx;
            this.request = request;
        }

        public void Next() {
            if (done) {
                return;
            }
            if (!posted) {
                ctx.PostDialogue(request);
                posted = true;
                return;
            }
            if (request.finished) {
                ctx.ClearDialogue(request);
                done = true;
            }
        }

        // Never shown, or closed at once if it is.
        public void FastForward() {
            if (done) {
                return;
            }
            ctx.SkipDialogue(request);
            posted = true;
            done = true;
        }

        public bool Done() {
            return done;
        }

        public void OnComplete() { }
    }
}

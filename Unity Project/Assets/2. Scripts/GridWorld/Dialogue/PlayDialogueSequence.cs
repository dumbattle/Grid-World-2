using LPE;

namespace GridWorld {
    // Posts the dialogue on its first tick, then waits. Done on the first tick after the text box
    // reports it finished.
    sealed class PlayDialogueSequence : ISequence {
        readonly CutsceneContext ctx;
        readonly DialogueRequest request;
        bool posted;
        bool done;

        public PlayDialogueSequence(CutsceneContext ctx, RunningCutscene cutscene, DialogueSO dialogue, SpeakerSO speaker) {
            this.ctx = ctx;
            request = new DialogueRequest(dialogue, cutscene, speaker);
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

        public bool Done() {
            return done;
        }

        public void OnComplete() { }
    }
}

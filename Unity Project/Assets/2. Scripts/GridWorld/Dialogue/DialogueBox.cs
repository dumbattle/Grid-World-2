namespace GridWorld {
    /// <summary>
    /// The text box's logic, outside the phases: which dialogue is open and which page shows.
    /// <see cref="Sync"/> follows the posted dialogue, and <see cref="Advance"/> turns the page, or
    /// closes the box and reports the dialogue finished after the last one.
    /// </summary>
    public class DialogueBox {
        DialogueRequest request;
        int page;

        public bool isOpen => request != null;
        public int pageIndex => page;
        public string text => request != null ? request.dialogue.GetPage(page) : null;

        /// <summary>Opens on a newly posted dialogue, or closes once it's gone. True if what shows changed.</summary>
        public bool Sync(DialogueUIContext ctx) {
            DialogueRequest current = null;
            // A finished dialogue stays posted until its cutscene's next tick, and mustn't reopen.
            if (ctx.TryGetDialogue(out var posted) && !posted.finished) {
                current = posted;
            }
            if (current == request) {
                return false;
            }
            request = current;
            page = 0;
            return true;
        }

        public void Advance(DialogueUIContext ctx) {
            if (request == null) {
                return;
            }
            if (page < request.dialogue.pageCount - 1) {
                page++;
                return;
            }
            ctx.FinishDialogue();
            request = null;
            page = 0;
        }
    }
}

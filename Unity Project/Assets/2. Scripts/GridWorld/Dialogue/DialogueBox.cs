using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// The text box's logic, outside the phases: which dialogue is open, which page shows, and the
    /// name and icon shown with it. <see cref="Sync"/> follows the posted dialogue, and
    /// <see cref="Advance"/> turns the page, or closes the box and reports the dialogue finished after
    /// the last one.
    /// </summary>
    public class DialogueBox {
        DialogueRequest request;
        int page;

        public bool isOpen => request != null;
        public int pageIndex => page;
        public string text => request != null ? request.dialogue.GetPage(page).pageText : null;
        /// <summary>The name to show, or null for no name tab.</summary>
        public string speakerName { get; private set; }
        /// <summary>The icon to show, or null for none.</summary>
        public Sprite icon { get; private set; }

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
            ShowSpeaker();
            return true;
        }

        public void Advance(DialogueUIContext ctx) {
            if (request == null) {
                return;
            }
            if (page < request.dialogue.pageCount - 1) {
                page++;
                ShowSpeaker();
                return;
            }
            ctx.FinishDialogue();
            request = null;
            page = 0;
            ShowSpeaker();
        }

        // Each of the name and the icon is the page's own, then its speaker's, unless the page hides it.
        void ShowSpeaker() {
            speakerName = null;
            icon = null;
            if (request == null) {
                return;
            }

            var dialogue = request.dialogue;
            var current = dialogue.GetPage(page);
            var speaker = dialogue.GetSpeaker(page, request.speaker);

            if (!current.isNameHidden) {
                var shownName = !string.IsNullOrEmpty(current.pageName) ? current.pageName : (speaker != null ? speaker.speakerName : null);
                speakerName = string.IsNullOrEmpty(shownName) ? null : shownName;
            }

            if (current.isIconHidden) {
                return;
            }
            if (current.pageIcon != null) {
                icon = current.pageIcon;
                return;
            }
            if (speaker == null) {
                return;
            }
            if (!speaker.TryGetIcon(current.pageExpression, out var sprite)) {
                Debug.LogWarning($"Dialogue '{dialogue.name}' page {page + 1} picks expression '{current.pageExpression}', which speaker '{speaker.name}' doesn't have. Showing its default icon.", dialogue);
            }
            icon = sprite != null ? sprite : null;
        }
    }
}

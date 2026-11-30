using System.Text;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// The text box's logic, outside the phases: which dialogue is open, which page shows, how much of
    /// it has appeared, and the name and icon shown with it. <see cref="Sync"/> follows the posted
    /// dialogue, <see cref="Reveal"/> shows more letters, and <see cref="Advance"/> completes the page,
    /// turns it, or closes the box and reports the dialogue finished after the last one.
    /// </summary>
    public class DialogueBox {
        DialogueRequest request;
        int page;
        // The page's letters without tags, so a blip can skip spaces and punctuation.
        string letters = "";
        int revealTicks;
        int completeTicks;
        int lettersSinceBlip;

        /// <summary>The settings used for the reveal and the blip. Null uses the defaults.</summary>
        public DialogueBoxSettingsSO settings { get; set; }

        public bool isOpen => request != null;
        public int pageIndex => page;
        /// <summary>Where the open dialogue shows. Bottom while the box is closed.</summary>
        public DialogueBoxPosition position => request != null ? request.dialogue.boxPosition : DialogueBoxPosition.Bottom;
        /// <summary>The whole page's text, tags included.</summary>
        public string text => request != null ? request.dialogue.GetPage(page).pageText : null;
        /// <summary>The name to show, or null for no name tab.</summary>
        public string speakerName { get; private set; }
        /// <summary>The icon to show, or null for none.</summary>
        public Sprite icon { get; private set; }
        /// <summary>The blip for the page's speaker, then the settings' default, or null.</summary>
        public AudioClip blip { get; private set; }
        /// <summary>How many of the page's letters have appeared, not counting tags.</summary>
        public int visibleCount { get; private set; }
        public int letterCount => letters.Length;
        public bool isPageComplete => request != null && visibleCount >= letters.Length;
        public bool isLastPage => request != null && page == request.dialogue.pageCount - 1;
        public bool hasChoices => request != null && request.dialogue.choiceCount > 0;
        /// <summary>True once the last page has appeared in a dialogue with choices.</summary>
        public bool isChoosing => hasChoices && isLastPage && isPageComplete;
        public int choiceCount => request != null ? request.dialogue.choiceCount : 0;
        /// <summary>The highlighted choice. Starts at the first.</summary>
        public int choiceIndex { get; private set; }

        public string GetChoice(int index) {
            return request.dialogue.GetChoice(index);
        }

        /// <summary>True while the page is complete, there are no choices to show, and the indicator is in the on half of its blink.</summary>
        public bool isIndicatorShown {
            get {
                if (!isPageComplete || isChoosing) {
                    return false;
                }
                int blink = settings != null ? settings.blinkTicks : DialogueBoxSettingsSO.DefaultIndicatorBlinkTicks;
                return blink <= 0 || (completeTicks / blink) % 2 == 0;
            }
        }

        int ticksPerCharacter => settings != null ? settings.revealTicks : DialogueBoxSettingsSO.DefaultTicksPerCharacter;
        int blipInterval => settings != null ? settings.blipEvery : DialogueBoxSettingsSO.DefaultBlipInterval;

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
            ShowPage();
            return true;
        }

        /// <summary>
        /// Moves the reveal on by a number of ticks, and the indicator's blink once the page is complete.
        /// True when a blip should play: on the first letter, then every blip interval, counting only
        /// letters and digits, and at most once per call.
        /// </summary>
        public bool Reveal(int ticks) {
            if (request == null || ticks <= 0) {
                return false;
            }
            if (isPageComplete) {
                completeTicks += ticks;
                return false;
            }

            int perCharacter = ticksPerCharacter;
            int target = letters.Length;
            if (perCharacter > 0) {
                revealTicks += ticks;
                target = Mathf.Min(letters.Length, revealTicks / perCharacter);
            }

            bool playBlip = false;
            int interval = blipInterval;
            while (visibleCount < target) {
                if (interval > 0 && char.IsLetterOrDigit(letters[visibleCount])) {
                    lettersSinceBlip++;
                    if (lettersSinceBlip >= interval) {
                        lettersSinceBlip = 0;
                        playBlip = true;
                    }
                }
                visibleCount++;
            }
            return playBlip && blip != null;
        }

        public void Advance(DialogueUIContext ctx) {
            if (request == null) {
                return;
            }
            if (!isPageComplete) {
                visibleCount = letters.Length;
                completeTicks = 0;
                return;
            }
            if (page < request.dialogue.pageCount - 1) {
                page++;
                ShowPage();
                return;
            }
            Finish(ctx, hasChoices ? choiceIndex : -1);
        }

        /// <summary>Moves the highlight up or down the choices, stopping at the ends. True if it moved.</summary>
        public bool MoveChoice(int delta) {
            if (!isChoosing) {
                return false;
            }
            int next = Mathf.Clamp(choiceIndex + delta, 0, choiceCount - 1);
            if (next == choiceIndex) {
                return false;
            }
            choiceIndex = next;
            return true;
        }

        /// <summary>
        /// While choosing, picks the dialogue's cancel choice and closes. Does nothing if it has none.
        /// True if it closed.
        /// </summary>
        public bool Cancel(DialogueUIContext ctx) {
            if (!isChoosing) {
                return false;
            }
            int cancel = request.dialogue.cancelChoiceIndex;
            if (cancel < 0) {
                return false;
            }
            Finish(ctx, cancel);
            return true;
        }

        void Finish(DialogueUIContext ctx, int choice) {
            ctx.FinishDialogue(choice);
            request = null;
            page = 0;
            ShowPage();
        }

        void ShowPage() {
            choiceIndex = 0;
            visibleCount = 0;
            revealTicks = 0;
            completeTicks = 0;
            // So the first letter of every page blips.
            lettersSinceBlip = Mathf.Max(0, blipInterval - 1);
            letters = "";
            ShowSpeaker();
            if (request == null) {
                return;
            }

            var builder = new StringBuilder();
            DialogueTextReveal.AppendVisible(text, builder);
            letters = builder.ToString();
            if (ticksPerCharacter <= 0) {
                visibleCount = letters.Length;
            }
        }

        // Each of the name and the icon is the page's own, then its speaker's, unless the page hides it.
        void ShowSpeaker() {
            speakerName = null;
            icon = null;
            blip = null;
            if (request == null) {
                return;
            }

            var dialogue = request.dialogue;
            var current = dialogue.GetPage(page);
            var speaker = dialogue.GetSpeaker(page, request.speaker);

            var speakerBlip = speaker != null ? speaker.blip : null;
            var fallbackBlip = settings != null ? settings.fallbackBlip : null;
            blip = speakerBlip != null ? speakerBlip : (fallbackBlip != null ? fallbackBlip : null);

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

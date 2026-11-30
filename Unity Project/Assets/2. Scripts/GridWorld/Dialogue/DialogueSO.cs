using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Player-facing text, as pages shown one at a time, and optional choices shown with the last page.
    /// Only the text box reads the pages and choices, so a game can add localization in one place.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Dialogue", fileName = "Dialogue")]
    public class DialogueSO : ScriptableObject {
        [Tooltip("Speaks every page that doesn't name its own speaker, instead of the speaking entity's. Usually empty.")]
        [SerializeField] SpeakerSO speaker;
        [Tooltip("Shown one at a time. Interact moves to the next page, and closes the box after the last.")]
        [SerializeField] DialoguePage[] pages = new DialoguePage[0];
        [Tooltip("Shown once the last page has appeared. The player picks one, and the cutscene reads which. Empty shows none.")]
        [SerializeField] string[] choices = new string[0];
        [Tooltip("The choice Cancel picks. -1 means Cancel does nothing.")]
        [SerializeField] int cancelChoice = -1;
        [Tooltip("Where on the screen the text box shows this dialogue.")]
        [SerializeField] DialogueBoxPosition position = DialogueBoxPosition.Bottom;

        public SpeakerSO speakerOverride => speaker;
        public DialogueBoxPosition boxPosition => position;
        public int pageCount => pages == null ? 0 : pages.Length;
        public int choiceCount => choices == null ? 0 : choices.Length;
        /// <summary>The choice Cancel picks, or -1 for none.</summary>
        public int cancelChoiceIndex => cancelChoice;

        public DialoguePage GetPage(int index) {
            return pages[index];
        }

        public string GetChoice(int index) {
            return choices[index];
        }

        /// <summary>
        /// Who speaks a page: its own speaker, then this dialogue's, then <paramref name="entitySpeaker"/>,
        /// the speaking entity's. Null if none is set.
        /// </summary>
        public SpeakerSO GetSpeaker(int index, SpeakerSO entitySpeaker) {
            var page = pages[index];
            if (page.pageSpeaker != null) {
                return page.pageSpeaker;
            }
            if (speaker != null) {
                return speaker;
            }
            return entitySpeaker;
        }
    }
}

using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Player-facing text, as pages shown one at a time. Only the text box reads the pages, so a game
    /// can add localization in one place.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Dialogue", fileName = "Dialogue")]
    public class DialogueSO : ScriptableObject {
        [Tooltip("Speaks every page that doesn't name its own speaker, instead of the speaking entity's. Usually empty.")]
        [SerializeField] SpeakerSO speaker;
        [Tooltip("Shown one at a time. Interact moves to the next page, and closes the box after the last.")]
        [SerializeField] DialoguePage[] pages = new DialoguePage[0];

        public SpeakerSO speakerOverride => speaker;
        public int pageCount => pages == null ? 0 : pages.Length;

        public DialoguePage GetPage(int index) {
            return pages[index];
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

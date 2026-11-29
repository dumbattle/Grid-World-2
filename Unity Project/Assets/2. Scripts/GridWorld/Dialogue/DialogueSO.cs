using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Player-facing text, as pages shown one at a time. Only the text box reads the pages, so a game
    /// can add localization in one place.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Dialogue", fileName = "Dialogue")]
    public class DialogueSO : ScriptableObject {
        [Tooltip("Shown one at a time. Interact moves to the next page, and closes the box after the last.")]
        [SerializeField, TextArea(2, 5)] string[] pages = new string[0];

        public int pageCount => pages == null ? 0 : pages.Length;

        public string GetPage(int index) {
            return pages[index];
        }
    }
}

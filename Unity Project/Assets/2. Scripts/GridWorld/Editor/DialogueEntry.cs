using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// One dialogue in a dialogue file, as written. Speakers and icons are still names, which
    /// <see cref="DialogueImporter"/> resolves to assets.
    /// </summary>
    public class DialogueEntry {
        /// <summary>The line of its '==' header.</summary>
        public int line;
        /// <summary>The <see cref="DialogueSO"/> asset's path, like Assets/8. Data/Dialogue.asset.</summary>
        public string assetPath;
        /// <summary>A speaker's file name or asset path, or null for none.</summary>
        public string speaker;
        public DialogueBoxPosition position = DialogueBoxPosition.Bottom;
        public List<DialogueEntryPage> pages = new List<DialogueEntryPage>();
        public List<string> choices = new List<string>();
        /// <summary>The choice Cancel picks, or -1 for none.</summary>
        public int cancelChoice = -1;
    }
}

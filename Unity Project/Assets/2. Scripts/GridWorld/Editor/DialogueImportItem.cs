using System.Collections.Generic;

namespace GridWorld {
    /// <summary>One dialogue to import: the asset it writes, its resolved content, and what changes.</summary>
    public class DialogueImportItem {
        public DialogueEntry entry;
        /// <summary>The asset already at the path, or null if importing creates it.</summary>
        public DialogueSO existing;
        public DialogueContent content;
        /// <summary>For an existing asset, what importing changes. Empty if it already matches.</summary>
        public List<string> changes = new List<string>();

        public bool isNew => existing == null;
        public bool hasChanges => isNew || changes.Count > 0;
    }
}

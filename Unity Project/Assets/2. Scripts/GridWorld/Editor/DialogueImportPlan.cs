using System.Collections.Generic;

namespace GridWorld {
    /// <summary>What a dialogue file would import, from <see cref="DialogueImporter.Prepare"/>.</summary>
    public class DialogueImportPlan {
        public DialogueFile file;
        public List<DialogueImportItem> items = new List<DialogueImportItem>();
        /// <summary>Speakers, icons, or paths that couldn't be resolved. Nothing imports while there are any.</summary>
        public List<string> errors = new List<string>();
    }
}

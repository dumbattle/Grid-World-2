using System.Collections.Generic;

namespace GridWorld {
    /// <summary>A parsed dialogue file: one or more dialogues, from <see cref="DialogueFileParser"/>.</summary>
    public class DialogueFile {
        public string source;
        public List<DialogueEntry> dialogues = new List<DialogueEntry>();
    }
}

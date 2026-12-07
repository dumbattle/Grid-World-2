namespace GridWorld {
    /// <summary>One page of a <see cref="DialogueEntry"/>, as written.</summary>
    public class DialogueEntryPage {
        public int line;
        public string text = "";
        /// <summary>A speaker's file name or asset path, or null for none.</summary>
        public string speaker;
        public string expression = "";
        public string name = "";
        /// <summary>A sprite's asset path, with '#SpriteName' for one cut from a sheet, or null for none.</summary>
        public string icon;
        public bool hideName;
        public bool hideIcon;
    }
}

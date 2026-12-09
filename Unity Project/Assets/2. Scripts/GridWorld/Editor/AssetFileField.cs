namespace GridWorld {
    /// <summary>One 'field: value' line of an asset file.</summary>
    public class AssetFileField {
        public int line;
        /// <summary>A path in mapread's form, such as expressions[0].icon or expressions.size.</summary>
        public string path;
        /// <summary>The text after the colon, trimmed. Quotes are still on it.</summary>
        public string value;
    }
}

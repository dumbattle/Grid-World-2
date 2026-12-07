namespace GridWorld {
    /// <summary>
    /// One line of a feature edit file. Every edit names the value it expects to find, so applying a
    /// file twice, or to an area that has changed since, can't do the wrong thing.
    /// </summary>
    public class FeatureEdit {
        public FeatureEditKind kind;
        public string id;
        /// <summary>For <see cref="FeatureEditKind.Set"/>, the component and field, like PatrolAIBehaviour.points[1].tile.</summary>
        public string path;
        /// <summary>For an add, attach, or detach, the component's class name.</summary>
        public string component;
        /// <summary>
        /// The expected current value, as tokens. For a remove, the tile the feature must be on. Null
        /// for an add, attach, or detach, and for a set on a component added earlier in the file.
        /// </summary>
        public string[] from;
        /// <summary>The new value, as tokens. For an add, its tile. Empty for a remove, attach, or detach.</summary>
        public string[] to;
        public int line;
        /// <summary>The line as written, without surrounding spaces.</summary>
        public string text;
    }
}

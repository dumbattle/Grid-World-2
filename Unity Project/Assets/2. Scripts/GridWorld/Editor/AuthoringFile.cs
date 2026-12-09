namespace GridWorld {
    /// <summary>
    /// One text file in <c>Maps/</c>, as the <see cref="AuthoringWindow"/> lists it: the world and
    /// area its header names, or the first problem that stopped it being read.
    /// </summary>
    public class AuthoringFile {
        public AuthoringFileKind kind;
        public string path;
        public string name;
        /// <summary>The world data asset's path, for specs and edit files.</summary>
        public string world;
        public string areaId;
        public int dialogueCount;
        public int assetCount;
        /// <summary>Null if the file can be listed under its area, or with the dialogue or asset files.</summary>
        public string error;
    }
}

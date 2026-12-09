using System.Collections.Generic;

namespace GridWorld {
    /// <summary>A parsed asset file: one or more assets, from <see cref="AssetFileParser"/>.</summary>
    public class AssetFile {
        public string source;
        public List<AssetFileEntry> assets = new List<AssetFileEntry>();
    }
}

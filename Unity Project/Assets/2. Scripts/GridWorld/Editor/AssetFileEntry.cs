using System.Collections.Generic;

namespace GridWorld {
    /// <summary>One asset in an asset file, as written. <see cref="AssetFileImporter"/> resolves it.</summary>
    public class AssetFileEntry {
        /// <summary>The line of its '==' header.</summary>
        public int line;
        /// <summary>The asset's path, like Assets/8. Data/Elder.asset.</summary>
        public string assetPath;
        /// <summary>The class named by 'type:', or null if the asset has none.</summary>
        public string typeName;
        public int typeLine;
        /// <summary>In file order, which is the order they're written in.</summary>
        public List<AssetFileField> fields = new List<AssetFileField>();
    }
}

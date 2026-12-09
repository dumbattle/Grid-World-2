using System.Collections.Generic;

namespace GridWorld {
    /// <summary>What an asset file would import, from <see cref="AssetFileImporter.Prepare"/>.</summary>
    public class AssetFileImportPlan {
        public AssetFile file;
        public List<AssetFileImportItem> items = new List<AssetFileImportItem>();
        /// <summary>Types, fields, values, or paths that are wrong. Nothing imports while there are any.</summary>
        public List<string> errors = new List<string>();
        /// <summary>Changes that import but need a second look, such as a progress key's ID changing.</summary>
        public List<string> warnings = new List<string>();
    }
}

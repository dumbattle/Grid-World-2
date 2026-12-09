using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>One asset to import: its class, the asset it writes, and what changes.</summary>
    public class AssetFileImportItem {
        public AssetFileEntry entry;
        public Type type;
        /// <summary>True if importing creates the asset.</summary>
        public bool isNew;
        /// <summary>The asset at the path: the existing one, or after <see cref="AssetFileImporter.Commit"/>, the new one.</summary>
        public ScriptableObject asset;
        /// <summary>For an existing asset, each field importing changes, as 'field: old → new'. Empty if it already matches.</summary>
        public List<string> changes = new List<string>();
        /// <summary>For a progress key, its ID before and after importing. The old ID is null for a new key.</summary>
        public string oldKeyId;
        public string newKeyId;

        public bool hasChanges => isNew || changes.Count > 0;
    }
}

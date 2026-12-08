using System.Collections.Generic;

namespace GridWorld {
    /// <summary>Every progress value set so far, by key ID compared ignoring case. A missing key reads 0.</summary>
    public class WorldProgress {
        public readonly Dictionary<string, int> id2value = new Dictionary<string, int>(FeatureIds.comparer);
    }
}

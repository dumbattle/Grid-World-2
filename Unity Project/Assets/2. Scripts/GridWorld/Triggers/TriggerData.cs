using System;
using UnityEngine;

namespace GridWorld {
    [Serializable]
    public sealed class TriggerData : IdentifiedFeatureData {
        [SerializeField] Vector2Int localTile;
        [SerializeField] Vector2Int tileCount;
        [SerializeReference] ICutscene trigger;

        /// <summary>Area-local tiles.</summary>
        public RectInt tiles => new RectInt(localTile, tileCount);
        public ICutscene cutscene => trigger;

        public TriggerData(Vector2Int tile, Vector2Int size, ICutscene cutscene) {
            localTile = tile;
            tileCount = size;
            trigger = cutscene;
        }
    }
}

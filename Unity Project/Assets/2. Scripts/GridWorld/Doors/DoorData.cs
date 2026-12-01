using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    [Serializable]
    public sealed class DoorData : IdentifiedFeatureData {
        [SerializeField] Vector2Int localTile;
        [SerializeField] Vector2Int tileCount;
        [SerializeField] string destinationAreaId;
        [SerializeField] Vector2Int destinationLocalTile;
        [SerializeField] Direction4.Enum facing;

        /// <summary>Area-local tiles.</summary>
        public RectInt tiles => new RectInt(localTile, tileCount);
        public string destinationArea => destinationAreaId;
        /// <summary>Local to the destination area.</summary>
        public Vector2Int destinationTile => destinationLocalTile;
        public Direction4.Enum arrivalFacing => facing;

        public DoorData(Vector2Int tile, Vector2Int size, string destinationArea, Vector2Int destinationTile, Direction4.Enum arrivalFacing) {
            localTile = tile;
            tileCount = size;
            destinationAreaId = destinationArea;
            destinationLocalTile = destinationTile;
            facing = arrivalFacing;
        }
    }
}

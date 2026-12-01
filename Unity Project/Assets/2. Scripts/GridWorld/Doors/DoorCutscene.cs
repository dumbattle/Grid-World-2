using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Takes the player to a tile in another area: fade out, teleport and face, fade in. The tile is
    /// local to its area, since interior offsets can change between bakes. Doors play it, and it can
    /// be picked on triggers and interact tiles too.
    /// </summary>
    [Serializable]
    public class DoorCutscene : ICutscene {
        [Tooltip("The ID of the area to go to.")]
        [SerializeField] string areaId = "";
        [Tooltip("The tile to arrive on, local to that area.")]
        [SerializeField] Vector2Int tile;
        [Tooltip("The direction to face on arrival.")]
        [SerializeField] Direction4.Enum facing = Direction4.Enum.down;

        public string destinationArea => areaId;
        public Vector2Int destinationTile => tile;
        public Direction4.Enum arrivalFacing => facing;

        public DoorCutscene() { }

        public DoorCutscene(string areaId, Vector2Int tile, Direction4.Enum facing) {
            this.areaId = areaId;
            this.tile = tile;
            this.facing = facing;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (!ctx.TryGetWorldTile(areaId, tile, out var worldTile)) {
                throw new InvalidOperationException($"A door leads to {tile} in area '{areaId}', which isn't a tile of any area.");
            }
            Direction4 arrival = facing;
            if (arrival == null) {
                throw new InvalidOperationException($"A door to area '{areaId}' has no arrival facing.");
            }

            var player = ctx.GetPlayer();
            b.FadeOut();
            b.Teleport(player, worldTile);
            b.Face(player, arrival);
            b.FadeIn();
        }
    }
}

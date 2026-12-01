using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Takes the player to a tile in another area when they finish a step onto one of its tiles, with
    /// a fade. Doors share tiles with triggers, so a tile can't have both.
    /// </summary>
    public class DoorBehaviour : IdentifiedFeatureBehaviour {
        [Tooltip("Tiles covered, up and right from this object's tile.")]
        [SerializeField] Vector2Int size = Vector2Int.one;
        [Tooltip("The ID of the area the door leads to.")]
        [SerializeField] string destinationArea = "";
        [Tooltip("The tile to arrive on, local to the destination area. Usually beside its own door back, not on it.")]
        [SerializeField] Vector2Int destinationTile;
        [Tooltip("The direction the player faces on arrival.")]
        [SerializeField] Direction4.Enum arrivalFacing = Direction4.Enum.down;

        protected override IdentifiedFeatureData BakeRecord(WorldFeatureBaker baker) {
            if (size.x < 1 || size.y < 1) {
                baker.LogError(this, $"Door '{name}' has a size of {size}. Both sides need at least 1.");
                return null;
            }
            if (string.IsNullOrWhiteSpace(destinationArea)) {
                baker.LogError(this, $"Door '{name}' has no destination area.");
                return null;
            }
            if (arrivalFacing == Direction4.Enum.none) {
                baker.LogError(this, $"Door '{name}' has no arrival facing.");
                return null;
            }

            // The destination may not be baked yet, so this only warns. Startup checks it for real.
            var area = GetComponentInParent<AreaBehaviour>();
            if (area != null && area.world != null && !HasArea(area.world, destinationArea)) {
                Debug.LogWarning($"Area '{baker.areaId}': door '{name}' leads to area '{destinationArea}', which isn't in world data '{area.world.name}' yet.", this);
            }

            return new DoorData(baker.ToLocalTile(transform.position), size, destinationArea, destinationTile, arrivalFacing);
        }

        static bool HasArea(WorldDataSO world, string areaId) {
            var areas = world.areas;
            for (int i = 0; i < areas.Count; i++) {
                if (areas[i] != null && areas[i].areaId == areaId) {
                    return true;
                }
            }
            return false;
        }

        void OnDrawGizmos() {
            var corner = new Vector3(Mathf.Floor(transform.position.x), Mathf.Floor(transform.position.y));
            var extent = new Vector3(Mathf.Max(size.x, 1), Mathf.Max(size.y, 1));
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(corner + extent * 0.5f, extent - new Vector3(0.1f, 0.1f));
        }
    }
}

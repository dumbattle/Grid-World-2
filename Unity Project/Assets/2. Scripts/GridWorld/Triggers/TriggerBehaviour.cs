using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Plays a cutscene when the player finishes a step onto one of its tiles.
    /// </summary>
    public class TriggerBehaviour : IdentifiedFeatureBehaviour {
        [Tooltip("Tiles covered, up and right from this object's tile.")]
        [SerializeField] Vector2Int size = Vector2Int.one;
        [Tooltip("Plays when the player finishes a step onto one of these tiles.")]
        [SerializeReference, CutscenePicker] ICutscene cutscene;

        protected override IdentifiedFeatureData BakeRecord(WorldFeatureBaker baker) {
            if (size.x < 1 || size.y < 1) {
                baker.LogError(this, $"Trigger '{name}' has a size of {size}. Both sides need at least 1.");
                return null;
            }
            if (cutscene == null) {
                baker.LogError(this, $"Trigger '{name}' has no cutscene.");
                return null;
            }
            return new TriggerData(baker.ToLocalTile(transform.position), size, CutsceneCopy.Of(cutscene));
        }

        void OnDrawGizmos() {
            var corner = new Vector3(Mathf.Floor(transform.position.x), Mathf.Floor(transform.position.y));
            var extent = new Vector3(Mathf.Max(size.x, 1), Mathf.Max(size.y, 1));
            Gizmos.color = new Color(1f, 0.6f, 0f);
            Gizmos.DrawWireCube(corner + extent * 0.5f, extent - new Vector3(0.1f, 0.1f));
        }
    }
}

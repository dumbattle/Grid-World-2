using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Makes the NPC talk when the player faces it and presses interact: it turns to the player and
    /// shows its dialogue. Takes the place of an interact add-on.
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcTalkBehaviour : NpcAddonBehaviour {
        [Tooltip("What the NPC says.")]
        [SerializeField] DialogueSO dialogue;

        public override NpcAddonData Bake(WorldFeatureBaker baker, Vector2Int localTile) {
            if (dialogue == null) {
                baker.LogError(this, $"NPC '{name}' has a talk add-on with no dialogue.");
                return null;
            }
            if (dialogue.pageCount == 0) {
                baker.LogError(this, $"NPC '{name}' has a talk add-on whose dialogue '{dialogue.name}' has no pages.");
                return null;
            }
            return new NpcTalkData(dialogue);
        }
    }
}

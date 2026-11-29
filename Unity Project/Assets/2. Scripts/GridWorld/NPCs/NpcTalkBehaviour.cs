using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Makes the NPC talk when the player faces it and presses interact: it turns to the player and
    /// shows its dialogue, spoken by the NPC. Takes the place of an interact add-on.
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
            WarnAboutExpressions(baker);
            return new NpcTalkData(dialogue);
        }

        // The box falls back to the default icon, so these only warn.
        void WarnAboutExpressions(WorldFeatureBaker baker) {
            var npc = GetComponent<NpcBehaviour>();
            var definition = npc != null ? npc.entityDefinition : null;
            var entitySpeaker = definition != null ? definition.dialogueSpeaker : null;

            for (int i = 0; i < dialogue.pageCount; i++) {
                var page = dialogue.GetPage(i);
                if (string.IsNullOrEmpty(page.pageExpression) || page.isIconHidden || page.pageIcon != null) {
                    continue;
                }
                var speaker = dialogue.GetSpeaker(i, entitySpeaker);
                if (speaker == null) {
                    Debug.LogWarning($"Area '{baker.areaId}': NPC '{name}' says dialogue '{dialogue.name}', whose page {i + 1} picks expression '{page.pageExpression}' but has no speaker.", this);
                } else if (!speaker.TryGetIcon(page.pageExpression, out _)) {
                    Debug.LogWarning($"Area '{baker.areaId}': NPC '{name}' says dialogue '{dialogue.name}', whose page {i + 1} picks expression '{page.pageExpression}', which speaker '{speaker.name}' doesn't have.", this);
                }
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Makes the NPC talk when the player faces it and presses interact: it turns to the player and
    /// shows its dialogue, spoken by the NPC. Takes the place of an interact add-on. While one of its
    /// variants holds, the first that does replaces the dialogue.
    /// </summary>
    [DisallowMultipleComponent]
    public class NpcTalkBehaviour : NpcAddonBehaviour {
        [Tooltip("What the NPC says when none of its variants holds.")]
        [SerializeField] DialogueSO dialogue;
        [Tooltip("Optional. The NPC says the first variant whose condition holds, or the dialogue above if none does. Checked each time the player talks.")]
        [SerializeField] List<TalkVariant> variants = new();

        // The Inspector's + duplicates the last variant, and the duplicate still points at that
        // variant's condition, so editing one would change both. Gives it its own copy.
        void OnValidate() {
            for (int i = 1; i < variants.Count; i++) {
                var condition = variants[i]?.condition;
                if (condition == null) {
                    continue;
                }
                for (int j = 0; j < i; j++) {
                    if (ReferenceEquals(variants[j]?.condition, condition)) {
                        variants[i] = new TalkVariant(ProgressConditionCopy.Of(condition), variants[i].variantDialogue);
                        break;
                    }
                }
            }
        }

        public override NpcAddonData Bake(WorldFeatureBaker baker, Vector2Int localTile) {
            if (dialogue == null) {
                baker.LogError(this, $"NPC '{name}' has a talk add-on with no dialogue.");
                return null;
            }
            if (dialogue.pageCount == 0) {
                baker.LogError(this, $"NPC '{name}' has a talk add-on whose dialogue '{dialogue.name}' has no pages.");
                return null;
            }
            var copies = new TalkVariant[variants.Count];
            for (int i = 0; i < variants.Count; i++) {
                string error = variants[i] == null ? "It's empty." : variants[i].FindError();
                if (error != null) {
                    baker.LogError(this, $"NPC '{name}' has a bad talk variant {i + 1}. {error}");
                    return null;
                }
                copies[i] = variants[i].Copy();
            }

            WarnAboutExpressions(baker, dialogue);
            foreach (var variant in variants) {
                WarnAboutExpressions(baker, variant.variantDialogue);
            }
            return new NpcTalkData(dialogue, copies);
        }

        // The box falls back to the default icon, so these only warn.
        void WarnAboutExpressions(WorldFeatureBaker baker, DialogueSO dialogue) {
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

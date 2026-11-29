using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    [Serializable]
    public sealed class NpcTalkData : NpcAddonData {
        [SerializeField] DialogueSO dialogue;

        public DialogueSO talkDialogue => dialogue;

        public NpcTalkData(DialogueSO dialogue) {
            this.dialogue = dialogue;
        }

        public override void Validate(WorldSetupContext ctx, AreaDataSO area, string npc) {
            if (dialogue == null) {
                throw new InvalidOperationException($"{npc} has a talk add-on with no dialogue. Rebake the area.");
            }
            if (dialogue.pageCount == 0) {
                throw new InvalidOperationException($"{npc} has a talk add-on whose dialogue '{dialogue.name}' has no pages.");
            }
        }

        public override void Register(WorldSetupContext ctx, AreaDataSO area, EntityID id) {
            if (!ctx.TryAddEntityInteraction(id, new TalkCutscene(id))) {
                throw new InvalidOperationException($"Area '{area.areaId}' gives {id} a second interaction. An entity can have only one.");
            }
            ctx.AddDialogue(id, dialogue);
        }
    }
}

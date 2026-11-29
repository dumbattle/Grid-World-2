using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>Shows a dialogue and nothing else, such as for a sign on an interact tile.</summary>
    [Serializable]
    public class ShowDialogueCutscene : ICutscene {
        [Tooltip("The text to show.")]
        [SerializeField] DialogueSO dialogue;

        public ShowDialogueCutscene() { }

        public ShowDialogueCutscene(DialogueSO dialogue) {
            this.dialogue = dialogue;
        }

        public DialogueSO shownDialogue => dialogue;

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (dialogue == null) {
                throw new InvalidOperationException("It has no dialogue to show.");
            }
            b.PlayDialogue(dialogue);
        }
    }
}

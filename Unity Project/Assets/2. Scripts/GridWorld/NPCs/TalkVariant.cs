using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// A line a talking NPC says instead of its usual dialogue while a condition holds. The NPC says
    /// the first of its variants that holds, read each time the player talks to it.
    /// </summary>
    [Serializable]
    public sealed class TalkVariant {
        [Tooltip("While this holds, the NPC says this dialogue, unless an earlier variant holds too.")]
        [SerializeReference, ProgressConditionPicker] ProgressCondition when;
        [Tooltip("What the NPC says while the condition holds.")]
        [SerializeField] DialogueSO dialogue;

        public ProgressCondition condition => when;
        public DialogueSO variantDialogue => dialogue;

        public TalkVariant() { }

        public TalkVariant(ProgressCondition condition, DialogueSO dialogue) {
            when = condition;
            this.dialogue = dialogue;
        }

        /// <summary>What's wrong with the variant, or null if nothing is.</summary>
        public string FindError() {
            if (when == null) {
                return "It has no condition.";
            }
            string error = when.FindError();
            if (error != null) {
                return error;
            }
            if (dialogue == null) {
                return "It has no dialogue.";
            }
            if (dialogue.pageCount == 0) {
                return $"Its dialogue '{dialogue.name}' has no pages.";
            }
            return null;
        }

        /// <summary>A copy with its own condition, so a bake never shares one with the scene.</summary>
        internal TalkVariant Copy() {
            return new TalkVariant(ProgressConditionCopy.Of(when), dialogue);
        }
    }
}

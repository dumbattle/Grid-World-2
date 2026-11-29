using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// One page of a <see cref="DialogueSO"/>: its text, and anything that changes who's shown
    /// speaking it. The name and the icon are each set, replaced, or hidden on their own.
    /// </summary>
    [Serializable]
    public class DialoguePage {
        [SerializeField, TextArea(2, 5)] string text = "";
        [Tooltip("Who speaks this page. Empty uses the dialogue's speaker, then the speaking entity's.")]
        [SerializeField] SpeakerSO speaker;
        [Tooltip("Picks the speaker's icon by name. Empty, or a name the speaker doesn't have, shows its default icon.")]
        [SerializeField] string expression = "";
        [Tooltip("Shown instead of the speaker's name.")]
        [SerializeField] string nameOverride = "";
        [Tooltip("Shown instead of the speaker's icon. The expression is then ignored.")]
        [SerializeField] Sprite iconOverride;
        [SerializeField] bool hideName;
        [SerializeField] bool hideIcon;

        public string pageText => text;
        public SpeakerSO pageSpeaker => speaker;
        public string pageExpression => expression;
        public string pageName => nameOverride;
        public Sprite pageIcon => iconOverride;
        public bool isNameHidden => hideName;
        public bool isIconHidden => hideIcon;
    }
}

using UnityEngine;

namespace GridWorld {
    /// <summary>One page of a <see cref="DialogueContent"/>, with its speaker and icon resolved to assets.</summary>
    public class DialoguePageContent {
        public string text = "";
        public SpeakerSO speaker;
        public string expression = "";
        public string name = "";
        public Sprite icon;
        public bool hideName;
        public bool hideIcon;
    }
}

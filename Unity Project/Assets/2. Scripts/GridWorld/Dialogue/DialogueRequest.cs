namespace GridWorld {
    /// <summary>
    /// A dialogue a cutscene wants shown. The text box marks it finished when the player closes it,
    /// with the choice they picked, and the cutscene then clears it. <c>PlayDialogue</c> returns it, so
    /// a later <c>Extend</c> can branch on <see cref="choice"/>.
    /// </summary>
    public class DialogueRequest {
        public readonly DialogueSO dialogue;
        /// <summary>The speaking entity's speaker, for pages the dialogue doesn't give one. Can be null.</summary>
        public readonly SpeakerSO speaker;
        // The cutscene that posted it, or null. Ending that cutscene clears the request.
        internal readonly RunningCutscene owner;

        public bool finished { get; internal set; }
        /// <summary>The index of the picked choice. -1 until it's finished, and for a dialogue with no choices.</summary>
        public int choice { get; internal set; } = -1;

        public DialogueRequest(DialogueSO dialogue, RunningCutscene owner, SpeakerSO speaker = null) {
            this.dialogue = dialogue;
            this.owner = owner;
            this.speaker = speaker;
        }
    }
}

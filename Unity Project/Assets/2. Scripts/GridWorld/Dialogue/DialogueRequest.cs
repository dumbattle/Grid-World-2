namespace GridWorld {
    /// <summary>
    /// A dialogue a cutscene wants shown. The text box marks it finished when the player closes it,
    /// and the cutscene then clears it.
    /// </summary>
    public class DialogueRequest {
        public readonly DialogueSO dialogue;
        // The cutscene that posted it, or null. Ending that cutscene clears the request.
        internal readonly RunningCutscene owner;

        public bool finished { get; internal set; }

        public DialogueRequest(DialogueSO dialogue, RunningCutscene owner) {
            this.dialogue = dialogue;
            this.owner = owner;
        }
    }
}

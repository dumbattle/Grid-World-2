namespace GridWorld {
    /// <summary>
    /// What the screen fade should show, and whether it has got there. A cutscene sets the target,
    /// and the fade UI marks it reached between ticks. One cutscene holds the fade at a time.
    /// </summary>
    public class ScreenFadeState {
        public ScreenFadeTarget target { get; internal set; } = ScreenFadeTarget.Clear;
        public bool reached { get; internal set; } = true;

        // The cutscene holding the fade, or null.
        internal RunningCutscene owner;

        public bool isHeld => owner != null;
    }
}

using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// A game's settings for its text box: how fast letters appear, the text blip, and the advance
    /// indicator. A box with no settings asset uses the defaults here.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Dialogue Box Settings", fileName = "DialogueBoxSettings")]
    public class DialogueBoxSettingsSO : ScriptableObject {
        public const int DefaultTicksPerCharacter = 2;
        public const int DefaultBlipInterval = 2;
        public const int DefaultIndicatorBlinkTicks = 30;

        [Tooltip("Ticks between letters appearing. 0 shows each page at once.")]
        [SerializeField, Min(0)] int ticksPerCharacter = DefaultTicksPerCharacter;
        [Tooltip("A blip plays every this many letters, skipping spaces and punctuation. 0 turns blips off.")]
        [SerializeField, Min(0)] int blipInterval = DefaultBlipInterval;
        [Tooltip("Plays when the page's speaker has no blip, or the page has no speaker. Leave empty for none.")]
        [SerializeField] AudioClip defaultBlip;
        [Tooltip("Shown when the page is complete and another follows. Empty draws a small triangle.")]
        [SerializeField] Sprite nextPageIndicator;
        [Tooltip("Shown when the last page is complete. Empty uses the next page indicator.")]
        [SerializeField] Sprite lastPageIndicator;
        [Tooltip("Ticks the indicator stays on, then off. 0 keeps it on.")]
        [SerializeField, Min(0)] int indicatorBlinkTicks = DefaultIndicatorBlinkTicks;

        public int revealTicks => ticksPerCharacter;
        public int blipEvery => blipInterval;
        public AudioClip fallbackBlip => defaultBlip;
        public Sprite nextIndicator => nextPageIndicator;
        public Sprite lastIndicator => lastPageIndicator != null ? lastPageIndicator : nextPageIndicator;
        public int blinkTicks => indicatorBlinkTicks;
    }
}

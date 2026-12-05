using UnityEngine;
using UnityEngine.UIElements;

namespace GridWorld {
    /// <summary>
    /// Draws the screen fade with UI Toolkit: one full-screen element whose opacity moves toward the
    /// fade's target once per tick. Fading in waits until the scenes it's told about are ready, so a
    /// door shows its destination, not empty ground. Give its <c>UIDocument</c> a higher sort order
    /// than the dialogue box, so the fade covers it. The root drives it after the ticks.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ScreenFadeBehaviour : MonoBehaviour {
        public const string FadeClass = "gw-fade";

        [Tooltip("Ticks to fade fully out or in. 60 ticks is one second.")]
        [SerializeField, Min(1)] int fadeTicks = 16;
        [SerializeField] Color color = Color.black;

        VisualElement overlay;
        // 0 is clear and 1 is fully covered.
        float level;

        /// <summary>0 when clear, 1 when fully covered.</summary>
        public float coverage => level;

        void OnDisable() {
            if (overlay != null) {
                overlay.RemoveFromHierarchy();
                overlay = null;
            }
        }

        /// <summary>
        /// Once per frame, after the ticks: moves toward the target by <paramref name="ticks"/> ticks,
        /// and marks it reached once the screen shows it. Fading in holds until
        /// <paramref name="scenesReady"/> is true.
        /// </summary>
        public void Advance(ScreenFadeUIContext ctx, int ticks, bool scenesReady) {
            bool toBlack = ctx.GetFadeTarget() == ScreenFadeTarget.Black;
            float goal = toBlack ? 1f : 0f;

            if (toBlack || scenesReady) {
                // A target already reached that the screen doesn't show was snapped by fast forwarding.
                bool snapped = !ctx.IsFadePending() && level != goal;
                level = snapped ? goal : Mathf.MoveTowards(level, goal, ticks / (float)fadeTicks);
            }
            if (ctx.IsFadePending() && level == goal) {
                ctx.MarkFadeReached();
            }
            Show();
        }

        void Show() {
            if (!EnsureBuilt()) {
                return;
            }
            overlay.style.opacity = level;
            overlay.style.display = level > 0f ? DisplayStyle.Flex : DisplayStyle.None;
        }

        bool EnsureBuilt() {
            if (overlay != null && overlay.panel != null) {
                return true;
            }
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) {
                return false;
            }

            overlay = new VisualElement();
            overlay.pickingMode = PickingMode.Ignore;
            overlay.AddToClassList(FadeClass);
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0;
            overlay.style.right = 0;
            overlay.style.top = 0;
            overlay.style.bottom = 0;
            overlay.style.backgroundColor = color;
            root.Add(overlay);
            return true;
        }
    }
}

using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace GridWorld {
    /// <summary>
    /// Draws the <see cref="DialogueBox"/> with UI Toolkit, along the bottom of the screen, with a name
    /// tab on its top edge, an icon beside the text, and an indicator once the page is complete. The
    /// root drives it: it hands it Interact presses while it's open, syncs it after the ticks, and
    /// reveals letters by the frame's tick count.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBoxBehaviour : MonoBehaviour {
        static readonly Color background = new Color(0.08f, 0.08f, 0.12f, 0.92f);
        static readonly Color border = new Color(0.9f, 0.9f, 0.95f);

        [Tooltip("Reveal speed, blips, and the indicator. Empty uses the defaults.")]
        [SerializeField] DialogueBoxSettingsSO settings;
        [Tooltip("Plays the text blip. Empty plays no sound.")]
        [SerializeField] AudioSource audioSource;

        readonly DialogueBox box = new DialogueBox();
        readonly StringBuilder textBuilder = new StringBuilder();
        VisualElement panel;
        Label label;
        VisualElement nameTab;
        Label nameLabel;
        VisualElement iconImage;
        VisualElement indicator;
        // What the label and indicator last showed, so they're only rebuilt when it changes.
        int shownPage = -1;
        int shownCount = -1;
        bool shownIndicator;
        Sprite shownIndicatorSprite;

        public bool isOpen => box.isOpen;

        void Awake() {
            box.settings = settings;
        }

        void OnEnable() {
            // The document rebuilds its tree when it's enabled, so build again on the next refresh.
            panel?.RemoveFromHierarchy();
            panel = null;
            Refresh();
        }

        public void Advance(DialogueUIContext ctx) {
            box.Advance(ctx);
            Refresh();
        }

        public void Sync(DialogueUIContext ctx) {
            if (box.Sync(ctx)) {
                Refresh();
            }
        }

        /// <summary>Shows more letters, playing the blip when one is due. Called once per frame with that frame's tick count.</summary>
        public void Reveal(int ticks) {
            if (!box.isOpen) {
                return;
            }
            if (box.Reveal(ticks) && audioSource != null) {
                audioSource.PlayOneShot(box.blip);
            }
            RefreshReveal();
        }

        void Refresh() {
            if (!EnsureBuilt()) {
                return;
            }
            panel.style.display = box.isOpen ? DisplayStyle.Flex : DisplayStyle.None;

            nameTab.style.display = box.speakerName != null ? DisplayStyle.Flex : DisplayStyle.None;
            nameLabel.text = box.speakerName ?? "";

            var icon = box.icon;
            iconImage.style.display = icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            iconImage.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground(StyleKeyword.None);

            shownPage = -1;
            shownCount = -1;
            RefreshReveal();
        }

        void RefreshReveal() {
            if (panel == null) {
                return;
            }
            if (!box.isOpen) {
                label.text = "";
                indicator.style.display = DisplayStyle.None;
                shownIndicator = false;
                return;
            }

            if (box.pageIndex != shownPage || box.visibleCount != shownCount) {
                shownPage = box.pageIndex;
                shownCount = box.visibleCount;
                textBuilder.Clear();
                DialogueTextReveal.Build(box.text, box.visibleCount, textBuilder);
                label.text = textBuilder.ToString();
            }

            bool shown = box.isIndicatorShown;
            if (shown != shownIndicator) {
                shownIndicator = shown;
                indicator.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
            var sprite = settings == null ? null : (box.isLastPage ? settings.lastIndicator : settings.nextIndicator);
            if (sprite != shownIndicatorSprite) {
                shownIndicatorSprite = sprite;
                indicator.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : new StyleBackground(StyleKeyword.None);
                // An unassigned sprite field isn't a C# null, and DrawTriangle checks for one.
                indicator.userData = sprite != null ? sprite : null;
                indicator.MarkDirtyRepaint();
            }
        }

        bool EnsureBuilt() {
            if (panel != null && panel.panel != null) {
                return true;
            }
            var root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null) {
                return false;
            }

            panel = new VisualElement();
            panel.pickingMode = PickingMode.Ignore;
            var style = panel.style;
            style.position = Position.Absolute;
            style.left = Length.Percent(5);
            style.right = Length.Percent(5);
            style.bottom = Length.Percent(4);
            style.minHeight = Length.Percent(22);
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.FlexStart;
            style.paddingLeft = 24;
            style.paddingRight = 24;
            style.paddingTop = 24;
            style.paddingBottom = 16;
            SetFrame(style, 3, 8);

            iconImage = new VisualElement();
            iconImage.pickingMode = PickingMode.Ignore;
            iconImage.style.width = 96;
            iconImage.style.height = 96;
            iconImage.style.flexShrink = 0;
            iconImage.style.marginRight = 20;
            iconImage.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            panel.Add(iconImage);

            label = new Label();
            label.enableRichText = true;
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.color = Color.white;
            label.style.fontSize = 28;
            label.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(label);

            // Positioned against the panel, so it sits across the panel's top edge.
            nameTab = new VisualElement();
            nameTab.pickingMode = PickingMode.Ignore;
            nameTab.style.position = Position.Absolute;
            nameTab.style.left = 16;
            nameTab.style.top = -22;
            nameTab.style.paddingLeft = 14;
            nameTab.style.paddingRight = 14;
            nameTab.style.paddingTop = 4;
            nameTab.style.paddingBottom = 4;
            SetFrame(nameTab.style, 3, 6);

            nameLabel = new Label();
            nameLabel.style.color = Color.white;
            nameLabel.style.fontSize = 22;
            nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameTab.Add(nameLabel);
            panel.Add(nameTab);

            indicator = new VisualElement();
            indicator.pickingMode = PickingMode.Ignore;
            indicator.style.position = Position.Absolute;
            indicator.style.right = 20;
            indicator.style.bottom = 12;
            indicator.style.width = 20;
            indicator.style.height = 14;
            indicator.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            indicator.generateVisualContent += DrawTriangle;
            panel.Add(indicator);
            indicator.style.display = DisplayStyle.None;
            shownIndicator = false;
            shownIndicatorSprite = null;

            root.Add(panel);
            return true;
        }

        // The default indicator, when the settings give no sprite: a small triangle pointing down.
        static void DrawTriangle(MeshGenerationContext context) {
            if (context.visualElement.userData != null) {
                return;
            }
            var rect = context.visualElement.contentRect;
            var painter = context.painter2D;
            painter.fillColor = border;
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(rect.width, 0));
            painter.LineTo(new Vector2(rect.width / 2, rect.height));
            painter.ClosePath();
            painter.Fill();
        }

        static void SetFrame(IStyle style, float width, float radius) {
            style.backgroundColor = background;
            style.borderTopWidth = width;
            style.borderBottomWidth = width;
            style.borderLeftWidth = width;
            style.borderRightWidth = width;
            style.borderTopColor = border;
            style.borderBottomColor = border;
            style.borderLeftColor = border;
            style.borderRightColor = border;
            style.borderTopLeftRadius = radius;
            style.borderTopRightRadius = radius;
            style.borderBottomLeftRadius = radius;
            style.borderBottomRightRadius = radius;
        }
    }
}

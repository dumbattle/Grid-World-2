using UnityEngine;
using UnityEngine.UIElements;

namespace GridWorld {
    /// <summary>
    /// Draws the <see cref="DialogueBox"/> with UI Toolkit, along the bottom of the screen, with a name
    /// tab on its top edge and an icon beside the text. The root drives it: it hands it Interact
    /// presses while it's open, and syncs it after the ticks.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBoxBehaviour : MonoBehaviour {
        static readonly Color background = new Color(0.08f, 0.08f, 0.12f, 0.92f);
        static readonly Color border = new Color(0.9f, 0.9f, 0.95f);

        readonly DialogueBox box = new DialogueBox();
        VisualElement panel;
        Label label;
        VisualElement nameTab;
        Label nameLabel;
        VisualElement iconImage;

        public bool isOpen => box.isOpen;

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

        void Refresh() {
            if (!EnsureBuilt()) {
                return;
            }
            panel.style.display = box.isOpen ? DisplayStyle.Flex : DisplayStyle.None;
            label.text = box.isOpen ? box.text : "";

            nameTab.style.display = box.speakerName != null ? DisplayStyle.Flex : DisplayStyle.None;
            nameLabel.text = box.speakerName ?? "";

            var icon = box.icon;
            iconImage.style.display = icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            iconImage.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground(StyleKeyword.None);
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

            root.Add(panel);
            return true;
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

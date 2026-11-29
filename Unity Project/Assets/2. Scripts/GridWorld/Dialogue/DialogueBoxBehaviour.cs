using UnityEngine;
using UnityEngine.UIElements;

namespace GridWorld {
    /// <summary>
    /// Draws the <see cref="DialogueBox"/> with UI Toolkit, along the bottom of the screen. The root
    /// drives it: it hands it Interact presses while it's open, and syncs it after the ticks.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBoxBehaviour : MonoBehaviour {
        readonly DialogueBox box = new DialogueBox();
        VisualElement panel;
        Label label;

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
            style.paddingLeft = 24;
            style.paddingRight = 24;
            style.paddingTop = 16;
            style.paddingBottom = 16;
            style.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 0.92f);
            style.borderTopWidth = 3;
            style.borderBottomWidth = 3;
            style.borderLeftWidth = 3;
            style.borderRightWidth = 3;
            var border = new Color(0.9f, 0.9f, 0.95f);
            style.borderTopColor = border;
            style.borderBottomColor = border;
            style.borderLeftColor = border;
            style.borderRightColor = border;
            style.borderTopLeftRadius = 8;
            style.borderTopRightRadius = 8;
            style.borderBottomLeftRadius = 8;
            style.borderBottomRightRadius = 8;

            label = new Label();
            label.style.color = Color.white;
            label.style.fontSize = 28;
            label.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(label);

            root.Add(panel);
            return true;
        }
    }
}

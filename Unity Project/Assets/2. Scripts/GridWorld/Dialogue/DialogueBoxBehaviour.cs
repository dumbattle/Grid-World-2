using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace GridWorld {
    /// <summary>
    /// Draws the <see cref="DialogueBox"/> with UI Toolkit, with a name tab on its top edge, an icon
    /// beside the text, and an indicator once the page is complete. Its look comes from the default
    /// style sheet at <see cref="DefaultStyleSheetPath"/>, then the game's own sheets, which override it
    /// by the <c>gw-dialogue</c> class names. The root drives it: it hands it Interact presses while
    /// it's open, syncs it after the ticks, and reveals letters by the frame's tick count.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DialogueBoxBehaviour : MonoBehaviour {
        /// <summary>The default style sheet's path under a Resources folder.</summary>
        public const string DefaultStyleSheetPath = "GridWorld/DialogueBox";

        public const string BoxClass = "gw-dialogue";
        public const string TopClass = "gw-dialogue--top";
        public const string IconClass = "gw-dialogue__icon";
        public const string TextClass = "gw-dialogue__text";
        public const string NameTabClass = "gw-dialogue__name-tab";
        public const string NameClass = "gw-dialogue__name";
        public const string IndicatorClass = "gw-dialogue__indicator";
        public const string ChoicesClass = "gw-dialogue__choices";
        public const string ChoiceClass = "gw-dialogue__choice";
        public const string ChoiceSelectedClass = "gw-dialogue__choice--selected";
        public const string ChoiceCursorClass = "gw-dialogue__choice-cursor";
        public const string ChoiceTextClass = "gw-dialogue__choice-text";

        [Tooltip("Reveal speed, blips, and the indicator. Empty uses the defaults.")]
        [SerializeField] DialogueBoxSettingsSO settings;
        [Tooltip("Plays the text blip. Empty plays no sound.")]
        [SerializeField] AudioSource audioSource;
        [Tooltip("Added after the framework's default sheet, in order, so their rules override it.")]
        [SerializeField] StyleSheet[] styleSheets = new StyleSheet[0];

        readonly DialogueBox box = new DialogueBox();
        readonly StringBuilder textBuilder = new StringBuilder();
        VisualElement panel;
        Label label;
        VisualElement nameTab;
        Label nameLabel;
        VisualElement iconImage;
        VisualElement indicator;
        VisualElement choicesPanel;
        // One row per choice, kept and reused between dialogues.
        readonly List<VisualElement> choiceRows = new List<VisualElement>();
        readonly List<Label> choiceLabels = new List<Label>();
        // What the label, indicator, and choices last showed, so they're only rebuilt when it changes.
        int shownPage = -1;
        int shownCount = -1;
        bool shownIndicator;
        Sprite shownIndicatorSprite;
        bool shownChoosing;
        int shownChoice = -1;

        public bool isOpen => box.isOpen;
        public bool isChoosing => box.isChoosing;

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

        public void MoveChoice(int delta) {
            if (box.MoveChoice(delta)) {
                RefreshReveal();
            }
        }

        public void Cancel(DialogueUIContext ctx) {
            if (box.Cancel(ctx)) {
                Refresh();
            }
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
            panel.EnableInClassList(TopClass, box.position == DialogueBoxPosition.Top);

            nameTab.style.display = box.speakerName != null ? DisplayStyle.Flex : DisplayStyle.None;
            nameLabel.text = box.speakerName ?? "";

            var icon = box.icon;
            iconImage.style.display = icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            iconImage.style.backgroundImage = icon != null ? new StyleBackground(icon) : new StyleBackground(StyleKeyword.None);

            int choices = box.choiceCount;
            for (int i = 0; i < choices; i++) {
                if (i == choiceRows.Count) {
                    AddChoiceRow();
                }
                choiceLabels[i].text = box.GetChoice(i);
                choiceRows[i].style.display = DisplayStyle.Flex;
            }
            for (int i = choices; i < choiceRows.Count; i++) {
                choiceRows[i].style.display = DisplayStyle.None;
            }

            shownPage = -1;
            shownCount = -1;
            shownChoosing = !box.isChoosing;
            shownChoice = -1;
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
                choicesPanel.style.display = DisplayStyle.None;
                shownChoosing = false;
                return;
            }

            bool choosing = box.isChoosing;
            if (choosing != shownChoosing) {
                shownChoosing = choosing;
                choicesPanel.style.display = choosing ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (choosing && box.choiceIndex != shownChoice) {
                shownChoice = box.choiceIndex;
                for (int i = 0; i < box.choiceCount; i++) {
                    choiceRows[i].EnableInClassList(ChoiceSelectedClass, i == shownChoice);
                }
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

            panel = NewElement(BoxClass);
            AddStyleSheets(panel);

            iconImage = NewElement(IconClass);
            panel.Add(iconImage);

            label = new Label();
            label.pickingMode = PickingMode.Ignore;
            label.enableRichText = true;
            label.AddToClassList(TextClass);
            panel.Add(label);

            // Positioned against the panel, so it sits across the panel's top edge.
            nameTab = NewElement(NameTabClass);
            nameLabel = new Label();
            nameLabel.pickingMode = PickingMode.Ignore;
            nameLabel.AddToClassList(NameClass);
            nameTab.Add(nameLabel);
            panel.Add(nameTab);

            indicator = NewElement(IndicatorClass);
            indicator.generateVisualContent += DrawTriangle;
            panel.Add(indicator);
            indicator.style.display = DisplayStyle.None;
            shownIndicator = false;
            shownIndicatorSprite = null;

            // Positioned against the panel, so it sits just above or below the panel's right end.
            choicesPanel = NewElement(ChoicesClass);
            choicesPanel.style.display = DisplayStyle.None;
            panel.Add(choicesPanel);
            // The new panel has no rows yet, so the old ones can't be reused.
            choiceRows.Clear();
            choiceLabels.Clear();
            shownChoosing = false;
            shownChoice = -1;

            root.Add(panel);
            return true;
        }

        void AddStyleSheets(VisualElement element) {
            var defaultSheet = Resources.Load<StyleSheet>(DefaultStyleSheetPath);
            if (defaultSheet != null) {
                element.styleSheets.Add(defaultSheet);
            }
            else {
                Debug.LogError($"The text box's default style sheet is missing from Resources/{DefaultStyleSheetPath}.uss, so it shows unstyled.", this);
            }
            if (styleSheets == null) {
                return;
            }
            foreach (var sheet in styleSheets) {
                if (sheet != null) {
                    element.styleSheets.Add(sheet);
                }
            }
        }

        void AddChoiceRow() {
            var row = NewElement(ChoiceClass);

            var cursor = NewElement(ChoiceCursorClass);
            cursor.generateVisualContent += DrawCursor;
            row.Add(cursor);

            var text = new Label();
            text.pickingMode = PickingMode.Ignore;
            text.enableRichText = true;
            text.AddToClassList(ChoiceTextClass);
            row.Add(text);

            choicesPanel.Add(row);
            choiceRows.Add(row);
            choiceLabels.Add(text);
        }

        static VisualElement NewElement(string className) {
            var element = new VisualElement();
            element.pickingMode = PickingMode.Ignore;
            element.AddToClassList(className);
            return element;
        }

        // The choice cursor: a small triangle pointing right, in the element's color.
        static void DrawCursor(MeshGenerationContext context) {
            var element = context.visualElement;
            var rect = element.contentRect;
            var painter = context.painter2D;
            painter.fillColor = element.resolvedStyle.color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(rect.width, rect.height / 2));
            painter.LineTo(new Vector2(0, rect.height));
            painter.ClosePath();
            painter.Fill();
        }

        // The default indicator, when the settings give no sprite: a small triangle pointing down, in the element's color.
        static void DrawTriangle(MeshGenerationContext context) {
            var element = context.visualElement;
            if (element.userData != null) {
                return;
            }
            var rect = element.contentRect;
            var painter = context.painter2D;
            painter.fillColor = element.resolvedStyle.color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(rect.width, 0));
            painter.LineTo(new Vector2(rect.width / 2, rect.height));
            painter.ClosePath();
            painter.Fill();
        }
    }
}

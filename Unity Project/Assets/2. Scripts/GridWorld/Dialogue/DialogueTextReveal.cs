using System.Text;

namespace GridWorld {
    /// <summary>
    /// Reveals rich text letter by letter. A tag is a <c>&lt;…&gt;</c> with no <c>&lt;</c> inside it, and
    /// never counts as a letter, so it applies at once instead of showing as text. A <c>&lt;</c> with no
    /// closing <c>&gt;</c> is a letter.
    /// </summary>
    public static class DialogueTextReveal {
        // Hides the rest of the page without removing it, so the layout doesn't change as letters appear.
        const string HideTag = "<alpha=#00>";

        /// <summary>The number of letters that show, leaving out tags.</summary>
        public static int CountVisible(string text) {
            if (string.IsNullOrEmpty(text)) {
                return 0;
            }
            int count = 0;
            int i = 0;
            while (i < text.Length) {
                int tagEnd = FindTagEnd(text, i);
                if (tagEnd >= 0) {
                    i = tagEnd + 1;
                    continue;
                }
                count++;
                i++;
            }
            return count;
        }

        /// <summary>Appends the text's letters with its tags left out, as the reveal counts them.</summary>
        public static void AppendVisible(string text, StringBuilder output) {
            if (string.IsNullOrEmpty(text)) {
                return;
            }
            int i = 0;
            while (i < text.Length) {
                int tagEnd = FindTagEnd(text, i);
                if (tagEnd >= 0) {
                    i = tagEnd + 1;
                    continue;
                }
                output.Append(text[i]);
                i++;
            }
        }

        /// <summary>
        /// Appends the text with only its first <paramref name="visibleCount"/> letters showing. Every
        /// tag is kept, except colour tags in the hidden part, which could undo the hiding.
        /// </summary>
        public static void Build(string text, int visibleCount, StringBuilder output) {
            if (string.IsNullOrEmpty(text)) {
                return;
            }
            int shown = 0;
            bool hidden = false;
            int i = 0;
            while (i < text.Length) {
                int tagEnd = FindTagEnd(text, i);
                if (tagEnd >= 0) {
                    if (!hidden || !IsColourTag(text, i)) {
                        output.Append(text, i, tagEnd - i + 1);
                    }
                    i = tagEnd + 1;
                    continue;
                }
                if (!hidden && shown >= visibleCount) {
                    output.Append(HideTag);
                    hidden = true;
                }
                output.Append(text[i]);
                shown++;
                i++;
            }
        }

        // The index of the '>' closing a tag that starts at start, or -1 if there's no tag there.
        static int FindTagEnd(string text, int start) {
            if (text[start] != '<') {
                return -1;
            }
            for (int i = start + 1; i < text.Length; i++) {
                if (text[i] == '>') {
                    return i > start + 1 ? i : -1;
                }
                if (text[i] == '<') {
                    return -1;
                }
            }
            return -1;
        }

        static bool IsColourTag(string text, int start) {
            int nameStart = start + 1;
            if (nameStart < text.Length && text[nameStart] == '/') {
                nameStart++;
            }
            if (nameStart < text.Length && text[nameStart] == '#') {
                return true;
            }
            return StartsWith(text, nameStart, "color") || StartsWith(text, nameStart, "alpha") || StartsWith(text, nameStart, "mark");
        }

        static bool StartsWith(string text, int start, string name) {
            if (start + name.Length > text.Length) {
                return false;
            }
            return string.Compare(text, start, name, 0, name.Length, System.StringComparison.OrdinalIgnoreCase) == 0;
        }
    }
}

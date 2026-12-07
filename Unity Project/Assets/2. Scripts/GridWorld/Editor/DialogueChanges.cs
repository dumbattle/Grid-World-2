using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// What importing a dialogue would change, field by field and page by page, compared by page
    /// number. An empty list means the asset already matches.
    /// </summary>
    public static class DialogueChanges {
        const int MaxTextLength = 50;

        public static List<string> Describe(DialogueContent before, DialogueContent after) {
            var changes = new List<string>();
            Compare(changes, "speaker", Label(before.speaker), Label(after.speaker));
            Compare(changes, "position", Label(before.position), Label(after.position));

            int shared = Mathf.Min(before.pages.Count, after.pages.Count);
            for (int i = 0; i < shared; i++) {
                ComparePage(changes, $"page {i + 1}", before.pages[i], after.pages[i]);
            }
            for (int i = shared; i < after.pages.Count; i++) {
                changes.Add($"page {i + 1} added: {Quote(after.pages[i].text)}");
            }
            for (int i = shared; i < before.pages.Count; i++) {
                changes.Add($"page {i + 1} removed: {Quote(before.pages[i].text)}");
            }

            Compare(changes, "choices", Choices(before.choices), Choices(after.choices));
            Compare(changes, "cancel", Cancel(before), Cancel(after));
            return changes;
        }

        static void ComparePage(List<string> changes, string page, DialoguePageContent before, DialoguePageContent after) {
            if (before.text != after.text) {
                changes.Add($"{page} text: {Quote(before.text)} → {Quote(after.text)}");
            }
            Compare(changes, $"{page} speaker", Label(before.speaker), Label(after.speaker));
            Compare(changes, $"{page} expression", Quote(before.expression), Quote(after.expression));
            Compare(changes, $"{page} name", Quote(before.name), Quote(after.name));
            Compare(changes, $"{page} icon", Label(before.icon), Label(after.icon));
            Compare(changes, $"{page} hide name", YesNo(before.hideName), YesNo(after.hideName));
            Compare(changes, $"{page} hide icon", YesNo(before.hideIcon), YesNo(after.hideIcon));
        }

        static void Compare(List<string> changes, string what, string before, string after) {
            if (before != after) {
                changes.Add($"{what}: {before} → {after}");
            }
        }

        /// <summary>A speaker by its file name, or 'none'.</summary>
        public static string Label(SpeakerSO speaker) {
            return speaker == null ? DialogueFileParser.None : speaker.name;
        }

        /// <summary>A sprite by its asset path and name, or 'none'.</summary>
        public static string Label(Sprite sprite) {
            if (sprite == null) {
                return DialogueFileParser.None;
            }
            var path = AssetDatabase.GetAssetPath(sprite);
            return string.IsNullOrEmpty(path) ? sprite.name : $"{path}#{sprite.name}";
        }

        static string Label(DialogueBoxPosition position) {
            return position == DialogueBoxPosition.Top ? "top" : "bottom";
        }

        static string Choices(List<string> choices) {
            return choices.Count == 0 ? DialogueFileParser.None : string.Join(" | ", choices);
        }

        static string Cancel(DialogueContent content) {
            if (content.cancelChoice < 0) {
                return DialogueFileParser.None;
            }
            return content.cancelChoice < content.choices.Count ? content.choices[content.cancelChoice] : $"choice {content.cancelChoice + 1}";
        }

        static string YesNo(bool value) {
            return value ? "yes" : "no";
        }

        static string Quote(string text) {
            text = text.Replace("\n", "⏎");
            if (text.Length > MaxTextLength) {
                text = text.Substring(0, MaxTextLength) + "…";
            }
            return $"\"{text}\"";
        }
    }
}

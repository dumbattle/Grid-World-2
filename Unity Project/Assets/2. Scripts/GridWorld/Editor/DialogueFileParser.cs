using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace GridWorld {
    /// <summary>
    /// Reads dialogue files. Every problem is added to the error list with its file and line, so one
    /// pass reports them all. Doesn't touch the asset database: names stay names.
    /// </summary>
    /// <example>
    /// == Assets/8. Data/Talker.asset
    /// speaker: Villager
    /// position: bottom
    ///
    /// Hello! Nice day for it.
    /// ---
    /// [expression: happy, name: ???, hide icon]
    /// The meadow's just north of here.
    /// choices: Yes | No
    /// cancel: No
    /// </example>
    /// <remarks>
    /// A line starting with '#' is a comment, and a line starting with '\' is always text, with the
    /// '\' dropped, so text can start with anything the format would otherwise read.
    /// </remarks>
    public static class DialogueFileParser {
        public const string PageBreak = "---";
        public const string DialogueStart = "==";
        public const string None = "none";

        enum State {
            Header,
            Text,
            AfterChoices,
        }

        static readonly Regex KeyValue = new Regex(@"^([A-Za-z]+)\s*:\s*(.*)$");

        class Reader {
            public string source;
            public List<string> errors;
            public DialogueFile file;
            public DialogueEntry entry;
            public State state;
            public bool headerSeen;
            public bool cancelSeen;
            public string cancelText;
            public int cancelLine;
            public List<string> pageLines = new List<string>();
            public DialogueEntryPage page;
            public bool pageHasOverride;
            public HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            public void Error(int line, string message) {
                errors.Add($"{source}:{line}: {message}");
            }
        }

        public static DialogueFile Parse(string text, string source, List<string> errors) {
            var reader = new Reader { source = source, errors = errors, file = new DialogueFile { source = source } };
            var lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++) {
                ReadLine(reader, lines[i].TrimEnd(), i + 1);
            }
            FinishEntry(reader, lines.Length);
            return reader.file;
        }

        static void ReadLine(Reader r, string raw, int line) {
            var trimmed = raw.Trim();
            bool escaped = trimmed.StartsWith("\\");
            if (!escaped && trimmed.StartsWith("#")) {
                return;
            }
            if (!escaped && trimmed.StartsWith(DialogueStart)) {
                FinishEntry(r, line);
                StartEntry(r, trimmed.Substring(DialogueStart.Length).Trim(), line);
                return;
            }
            if (r.entry == null) {
                if (trimmed.Length > 0) {
                    r.Error(line, $"text before the first '{DialogueStart} <asset path>' line. Each dialogue starts with one.");
                }
                return;
            }

            if (r.state == State.Header) {
                if (trimmed.Length == 0) {
                    if (r.headerSeen) {
                        r.state = State.Text;
                    }
                    return;
                }
                var header = escaped ? null : KeyValue.Match(trimmed);
                if (header != null && header.Success) {
                    r.headerSeen = true;
                    ReadHeader(r, header.Groups[1].Value, header.Groups[2].Value.Trim(), line);
                    return;
                }
                r.state = State.Text;
            }

            if (r.state == State.AfterChoices) {
                if (trimmed.Length == 0) {
                    return;
                }
                var cancel = escaped ? null : KeyValue.Match(trimmed);
                if (cancel != null && cancel.Success && cancel.Groups[1].Value.Equals("cancel", StringComparison.OrdinalIgnoreCase)) {
                    if (r.cancelSeen) {
                        r.Error(line, "this dialogue already has a 'cancel:' line.");
                        return;
                    }
                    r.cancelSeen = true;
                    r.cancelText = Unquote(cancel.Groups[2].Value.Trim());
                    r.cancelLine = line;
                    return;
                }
                r.Error(line, $"only 'cancel:' can follow 'choices:'. Choices go after the last page, and the next dialogue starts with '{DialogueStart} <asset path>'.");
                return;
            }

            ReadText(r, raw, trimmed, escaped, line);
        }

        static void StartEntry(Reader r, string path, int line) {
            path = Unquote(path).Replace('\\', '/');
            r.entry = new DialogueEntry { line = line, assetPath = path };
            r.state = State.Header;
            r.headerSeen = false;
            r.cancelSeen = false;
            r.cancelText = null;
            r.page = null;
            r.pageLines.Clear();
            r.pageHasOverride = false;

            if (!path.StartsWith("Assets/") || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) {
                r.Error(line, $"'{path}' isn't an asset path. Write it like {DialogueStart} Assets/8. Data/Dialogue.asset.");
            }
            else if (!r.paths.Add(path)) {
                r.Error(line, $"'{path}' already has a dialogue earlier in the file.");
            }
        }

        static void ReadHeader(Reader r, string key, string value, int line) {
            value = Unquote(value);
            switch (key.ToLowerInvariant()) {
                case "speaker":
                    r.entry.speaker = NoneToNull(value);
                    return;
                case "position":
                    if (value.Equals("bottom", StringComparison.OrdinalIgnoreCase)) {
                        r.entry.position = DialogueBoxPosition.Bottom;
                    }
                    else if (value.Equals("top", StringComparison.OrdinalIgnoreCase)) {
                        r.entry.position = DialogueBoxPosition.Top;
                    }
                    else {
                        r.Error(line, $"position '{value}' isn't 'bottom' or 'top'.");
                    }
                    return;
                default:
                    r.Error(line, $"unknown header '{key}:'. A dialogue's header takes 'speaker:' and 'position:', and ends at a blank line. Start text that looks like a header with '\\'.");
                    return;
            }
        }

        static void ReadText(Reader r, string raw, string trimmed, bool escaped, int line) {
            if (!escaped && trimmed == PageBreak) {
                FinishPage(r, line);
                r.page = new DialogueEntryPage { line = line };
                return;
            }
            if (r.page == null) {
                if (trimmed.Length == 0) {
                    return;
                }
                r.page = new DialogueEntryPage { line = line };
            }

            bool pageEmpty = !r.pageHasOverride && !HasText(r.pageLines);
            if (!escaped && pageEmpty && trimmed.StartsWith("[")) {
                r.pageHasOverride = true;
                ReadOverride(r, trimmed, line);
                return;
            }
            if (!escaped) {
                var key = KeyValue.Match(trimmed);
                if (key.Success && key.Groups[1].Value.Equals("choices", StringComparison.OrdinalIgnoreCase)) {
                    FinishPage(r, line);
                    ReadChoices(r, key.Groups[2].Value, line);
                    r.state = State.AfterChoices;
                    return;
                }
                if (key.Success && key.Groups[1].Value.Equals("cancel", StringComparison.OrdinalIgnoreCase)) {
                    r.Error(line, "'cancel:' goes after a 'choices:' line.");
                    return;
                }
            }

            if (escaped) {
                int slash = raw.IndexOf('\\');
                raw = raw.Substring(0, slash) + raw.Substring(slash + 1);
            }
            r.pageLines.Add(raw);
        }

        static void ReadOverride(Reader r, string trimmed, int line) {
            if (!trimmed.EndsWith("]")) {
                r.Error(line, "a page's '[' line must end with ']'.");
                return;
            }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawItem in SplitOutsideQuotes(trimmed.Substring(1, trimmed.Length - 2), ',')) {
                var item = rawItem.Trim();
                if (item.Length == 0) {
                    r.Error(line, "a page's '[' line has an empty item.");
                    continue;
                }
                var flag = Regex.Replace(item, @"\s+", " ").ToLowerInvariant();
                if (flag == "hide name" || flag == "hide icon") {
                    if (!seen.Add(flag)) {
                        r.Error(line, $"'{flag}' is set twice.");
                    }
                    else if (flag == "hide name") {
                        r.page.hideName = true;
                    }
                    else {
                        r.page.hideIcon = true;
                    }
                    continue;
                }
                var match = KeyValue.Match(item);
                if (!match.Success) {
                    r.Error(line, $"'{item}' isn't a page setting. A page takes speaker:, expression:, name:, icon:, hide name, and hide icon.");
                    continue;
                }
                var key = match.Groups[1].Value.ToLowerInvariant();
                var value = Unquote(match.Groups[2].Value.Trim());
                if (key != "speaker" && key != "expression" && key != "name" && key != "icon") {
                    r.Error(line, $"unknown page setting '{key}:'. A page takes speaker:, expression:, name:, icon:, hide name, and hide icon.");
                    continue;
                }
                if (!seen.Add(key)) {
                    r.Error(line, $"'{key}:' is set twice.");
                    continue;
                }
                switch (key) {
                    case "speaker":
                        r.page.speaker = NoneToNull(value);
                        break;
                    case "expression":
                        r.page.expression = value;
                        break;
                    case "name":
                        r.page.name = value;
                        break;
                    case "icon":
                        r.page.icon = NoneToNull(value);
                        break;
                }
            }
        }

        static void ReadChoices(Reader r, string text, int line) {
            foreach (var rawChoice in text.Split('|')) {
                var choice = Unquote(rawChoice.Trim());
                if (choice.Length == 0) {
                    r.Error(line, "a choice is empty. Separate choices with '|'.");
                    continue;
                }
                r.entry.choices.Add(choice);
            }
        }

        static void FinishPage(Reader r, int line) {
            if (r.page == null) {
                if (r.state == State.Text) {
                    r.Error(line, "this page has no text.");
                }
                return;
            }
            int start = 0;
            int end = r.pageLines.Count;
            while (start < end && r.pageLines[start].Trim().Length == 0) {
                start++;
            }
            while (end > start && r.pageLines[end - 1].Trim().Length == 0) {
                end--;
            }
            var text = new StringBuilder();
            for (int i = start; i < end; i++) {
                if (i > start) {
                    text.Append('\n');
                }
                text.Append(r.pageLines[i]);
            }
            r.page.text = text.ToString();
            if (r.page.text.Length == 0) {
                r.Error(r.page.line, "this page has no text.");
            }
            r.entry.pages.Add(r.page);
            r.page = null;
            r.pageLines.Clear();
            r.pageHasOverride = false;
        }

        static void FinishEntry(Reader r, int line) {
            if (r.entry == null) {
                return;
            }
            if (r.state != State.AfterChoices) {
                if (r.page != null) {
                    FinishPage(r, line);
                }
            }
            if (r.entry.pages.Count == 0) {
                r.Error(r.entry.line, $"'{r.entry.assetPath}' has no pages.");
            }
            if (r.cancelSeen && r.cancelText != null && !r.cancelText.Equals(None, StringComparison.OrdinalIgnoreCase)) {
                int found = -1;
                for (int i = 0; i < r.entry.choices.Count; i++) {
                    if (r.entry.choices[i].Equals(r.cancelText, StringComparison.OrdinalIgnoreCase)) {
                        if (found >= 0) {
                            r.Error(r.cancelLine, $"cancel '{r.cancelText}' matches more than one choice.");
                        }
                        found = i;
                    }
                }
                if (found < 0) {
                    r.Error(r.cancelLine, $"cancel '{r.cancelText}' isn't one of the choices: {string.Join(" | ", r.entry.choices)}.");
                }
                r.entry.cancelChoice = found;
            }
            r.file.dialogues.Add(r.entry);
            r.entry = null;
        }

        static bool HasText(List<string> lines) {
            foreach (var line in lines) {
                if (line.Trim().Length > 0) {
                    return true;
                }
            }
            return false;
        }

        static List<string> SplitOutsideQuotes(string text, char separator) {
            var parts = new List<string>();
            var current = new StringBuilder();
            bool quoted = false;
            foreach (var c in text) {
                if (c == '"') {
                    quoted = !quoted;
                }
                if (c == separator && !quoted) {
                    parts.Add(current.ToString());
                    current.Clear();
                    continue;
                }
                current.Append(c);
            }
            parts.Add(current.ToString());
            return parts;
        }

        static string Unquote(string text) {
            if (text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"') {
                return text.Substring(1, text.Length - 2);
            }
            return text;
        }

        static string NoneToNull(string value) {
            return value.Length == 0 || value.Equals(None, StringComparison.OrdinalIgnoreCase) ? null : value;
        }
    }
}

"""Capability naming review: checks that context and permission names say what they grant.

Reads GridWorld's C# source (never writes to it) and produces:

    names    Each context with its permission list. Nothing else: this is all the blind
             prediction run sees.
    grants   For each permission, the signatures and summaries of the functions it allows.
             The comparison run checks the predictions against this.
    run      Writes both, then runs the prediction and comparison passes with the Claude CLI,
             and saves everything to a dated folder under output/.

    py .claude/skills/capability-review/extract.py names
    py .claude/skills/capability-review/extract.py grants
    py .claude/skills/capability-review/extract.py run [--model NAME] [--effort LEVEL]

The Claude runs use --setting-sources user and no tools, from a temporary folder, so they see
no CLAUDE.md, rules, docs, project memory or code: only what this script gives them.

Both passes read naming-rules.md. Only the comparison pass reads accepted.md, the findings the
owner has ruled intentional. Both use the same model and effort by default, so runs stay
comparable.

Permission groups (an interface that inherits IPerm_* interfaces) aren't supported. The script
stops if it finds one, so the pipeline gets taught to expand them when they're added.
"""

import argparse
import datetime
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
SCRIPTS = os.path.join(REPO, "Unity Project", "Assets", "2. Scripts")
SOURCE = os.path.join(SCRIPTS, "GridWorld")
EXCLUDED_DIRS = {"Tests"}
OUTPUT = os.path.join(HERE, "output")
DEFAULT_MODEL = "opus"
DEFAULT_EFFORT = "high"

BASE_CONTEXT = "WorldFunctionContext"
BASE_INTERFACE = "IWorldFunctionContext"
PERM_PREFIX = "IPerm_"

CONTEXT_CLASS = re.compile(r"\bclass\s+(\w+)\s*:\s*" + BASE_CONTEXT + r"\b([^{]*)\{")
DIRECT_CONTEXT = re.compile(r"\bclass\s+(\w+)\s*:[^{]*\b" + BASE_INTERFACE + r"\b")
PERM_GROUP = re.compile(r"\binterface\s+(\w+)\s*:[^{]*\b" + PERM_PREFIX + r"\w+")
PERM_DECLARATION = re.compile(r"\binterface\s+(" + PERM_PREFIX + r"\w+)\b")
EXTENSION_THIS = re.compile(r"\(\s*this\s+T\s+\w+")
METHOD_HEAD = re.compile(r"static\s+(?P<ret>.+?)\s+(?P<name>\w+)\s*<\s*T\s*>\s*$", re.S)
WHERE_CLAUSE = re.compile(r"\s*where\s+T\s*:\s*([^{;]+)")
DOC_LINE = re.compile(r"^\s*///\s?(.*)$")


def fail(message):
    print(f"capability-review: {message}", file=sys.stderr)
    sys.exit(1)


def source_files():
    for root, dirs, files in os.walk(SOURCE):
        dirs[:] = sorted(d for d in dirs if d not in EXCLUDED_DIRS)
        for name in sorted(files):
            if name.endswith(".cs"):
                yield os.path.join(root, name)


def read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read()


def strip_comments(text):
    """Blanks out comments but keeps offsets, so doc comments can still be read from the original."""
    def blank(match):
        return re.sub(r"[^\n]", " ", match.group(0))
    return re.sub(r"//[^\n]*|/\*.*?\*/", blank, text, flags=re.S)


def doc_summary(original, offset):
    """The XML doc comment directly above the declaration at offset, as one plain line."""
    lines = original[:offset].split("\n")
    lines.pop()  # The declaration's own line, up to the declaration.
    doc = []
    while lines:
        match = DOC_LINE.match(lines[-1])
        if not match:
            break
        doc.insert(0, match.group(1))
        lines.pop()
    text = " ".join(doc)
    text = re.sub(r'<(?:see|seealso)\s+cref="([^"]+)"\s*/>', r"\1", text)
    text = re.sub(r'<(?:paramref|typeparamref)\s+name="([^"]+)"\s*/>', r"\1", text)
    summary = re.search(r"<summary>(.*?)</summary>", text, re.S)
    text = summary.group(1) if summary else ""
    text = re.sub(r"<[^>]+>", "", text)
    return re.sub(r"\s+", " ", text).strip()


def matching_paren(text, start):
    depth = 0
    for i in range(start, len(text)):
        if text[i] == "(":
            depth += 1
        elif text[i] == ")":
            depth -= 1
            if depth == 0:
                return i
    return -1


def split_params(params):
    parts, depth, current = [], 0, ""
    for ch in params:
        if ch in "<([":
            depth += 1
        elif ch in ">)]":
            depth -= 1
        if ch == "," and depth == 0:
            parts.append(current.strip())
            current = ""
        else:
            current += ch
    if current.strip():
        parts.append(current.strip())
    return parts


def scan():
    contexts = {}       # name -> [perm, ...]
    functions = []      # dicts: name, ret, params, perms, summary, file
    declared_perms = set()
    problems = []

    for path in source_files():
        original = read(path)
        code = strip_comments(original)
        rel = os.path.relpath(path, SCRIPTS).replace("\\", "/")

        for match in PERM_GROUP.finditer(code):
            fail(f"{rel}: '{match.group(1)}' inherits permissions. Permission groups aren't "
                 f"supported yet: teach extract.py to expand them into their members, and decide "
                 f"whether the blind run sees the group's name.")
        declared_perms.update(PERM_DECLARATION.findall(code))

        for match in CONTEXT_CLASS.finditer(code):
            name, bases = match.group(1), match.group(2)
            perms = [b.strip() for b in bases.split(",") if b.strip()]
            for perm in perms:
                if not perm.startswith(PERM_PREFIX):
                    problems.append(f"{rel}: context {name} has a base '{perm}' that isn't a permission.")
            contexts[name] = [p for p in perms if p.startswith(PERM_PREFIX)]
        for match in DIRECT_CONTEXT.finditer(code):
            if match.group(1) not in contexts and match.group(1) != BASE_CONTEXT:
                problems.append(f"{rel}: {match.group(1)} implements {BASE_INTERFACE} directly, "
                                f"so it isn't reviewed. Derive it from {BASE_CONTEXT}.")

        for match in EXTENSION_THIS.finditer(code):
            open_paren = match.start()
            head_start = code.rfind("static", 0, open_paren)
            head = METHOD_HEAD.match(code, head_start, open_paren) if head_start >= 0 else None
            if not head:
                problems.append(f"{rel}: couldn't read the extension method at offset {open_paren}.")
                continue
            close_paren = matching_paren(code, open_paren)
            where = WHERE_CLAUSE.match(code, close_paren + 1)
            if close_paren < 0 or not where:
                problems.append(f"{rel}: {head.group('name')} has no 'where T' clause.")
                continue
            constraints = [c.strip() for c in where.group(1).split(",") if c.strip()]
            line_start = code.rfind("\n", 0, head_start) + 1
            functions.append({
                "name": head.group("name"),
                "ret": re.sub(r"\s+", " ", head.group("ret")).strip(),
                "params": split_params(code[open_paren + 1:close_paren])[1:],
                "perms": sorted(c for c in constraints if c.startswith(PERM_PREFIX)),
                "summary": doc_summary(original, line_start),
                "file": rel,
            })

    if not contexts:
        fail(f"no contexts found under {SOURCE}.")
    return contexts, functions, declared_perms, problems


def names_report(contexts):
    out = ["# Contexts and their permissions", ""]
    for name in sorted(contexts):
        out.append(f"## {name}")
        out.extend(f"- {perm}" for perm in contexts[name])
        if not contexts[name]:
            out.append("- (no permissions)")
        out.append("")
    return "\n".join(out)


def signature(fn, contexts):
    params = ", ".join(fn["params"])
    line = f"- `{fn['ret']} {fn['name']}({params})`"
    if fn["summary"]:
        line += f": {fn['summary']}"
    if fn["ret"] in contexts:
        held = ", ".join(contexts[fn["ret"]]) or "nothing"
        line += f" **Hands out {fn['ret']}, which holds: {held}.**"
    return line


def holders_of(perm, contexts):
    return sorted(name for name, perms in contexts.items() if perm in perms)


def grants_report(contexts, functions, declared_perms, problems):
    held = {perm for perms in contexts.values() for perm in perms}
    groups = {}
    for fn in functions:
        groups.setdefault(tuple(fn["perms"]), []).append(fn)

    out = ["# What each permission allows", "",
           "Functions are extension methods on a context. A function listed under several "
           "permissions needs all of them at once.", ""]
    singles = sorted(k for k in groups if len(k) == 1)
    combos = sorted(k for k in groups if len(k) > 1)
    for key in singles + combos:
        out.append(f"## {' + '.join(key)}")
        for perm in key:
            holders = ", ".join(holders_of(perm, contexts)) or "no context"
            prefix = f"{perm} is held" if len(key) > 1 else "Held"
            out.append(f"{prefix} by: {holders}.")
        out.append("")
        out.extend(signature(fn, contexts) for fn in groups[key])
        out.append("")

    allowed = {perm for key in groups for perm in key}
    held_only = sorted(held - allowed)
    if held_only:
        out.append("## Held by a context but allowing no function")
        out.extend(f"- {perm}, held by: {', '.join(holders_of(perm, contexts))}" for perm in held_only)
        out.append("")
    unused = sorted(declared_perms - held - allowed)
    if unused:
        out.append("## Declared but neither held nor used")
        out.extend(f"- {perm}" for perm in unused)
        out.append("")
    if () in groups:
        out.append("## Needing no permission (helpers with no gameplay effect)")
        out.extend(signature(fn, contexts) for fn in groups[()])
        out.append("")
    if problems:
        out.append("## Extraction problems")
        out.extend(f"- {p}" for p in problems)
        out.append("")
    return "\n".join(out)


def prompt_file(name):
    return read(os.path.join(HERE, name)).strip()


def ask_claude(prompt, model, effort):
    exe = shutil.which("claude")
    if not exe:
        fail("the claude CLI isn't on PATH.")
    args = [exe, "-p", "--setting-sources", "user", "--tools", "", "--no-session-persistence",
            "--model", model, "--effort", effort]
    with tempfile.TemporaryDirectory() as cwd:
        result = subprocess.run(args, input=prompt, capture_output=True, text=True,
                                encoding="utf-8", cwd=cwd)
    if result.returncode != 0:
        fail(f"claude exited with {result.returncode}:\n{result.stderr or result.stdout}")
    return result.stdout.strip()


def build_prompt(brief, sections):
    parts = [prompt_file(brief)] + sections
    return "\n\n---\n\n".join(parts) + "\n"


def write(folder, name, text):
    with open(os.path.join(folder, name), "w", encoding="utf-8", newline="\n") as f:
        f.write(text.rstrip() + "\n")


def run(contexts, functions, declared_perms, problems, model, effort):
    names = names_report(contexts)
    grants = grants_report(contexts, functions, declared_perms, problems)
    rules = "# Naming rules\n\n" + prompt_file("naming-rules.md")
    accepted = "# Accepted findings\n\n" + prompt_file("accepted.md")

    os.makedirs(OUTPUT, exist_ok=True)
    ignore = os.path.join(OUTPUT, ".gitignore")
    if not os.path.exists(ignore):
        write(OUTPUT, ".gitignore", "*")
    folder = os.path.join(OUTPUT, datetime.datetime.now().strftime("%Y-%m-%d_%H%M%S"))
    os.makedirs(folder)
    write(folder, "names.md", names)
    write(folder, "grants.md", grants)
    print(f"Wrote names and grants to {folder} (model {model}, effort {effort})")

    print("Running the prediction pass...", flush=True)
    prediction = ask_claude(build_prompt("predict.md", [rules, names]), model, effort)
    write(folder, "prediction.md", prediction)

    print("Running the comparison pass...", flush=True)
    comparison = ask_claude(build_prompt("compare.md", [
        rules,
        accepted,
        "# The prediction\n\n" + prediction,
        grants,
    ]), model, effort)
    write(folder, "comparison.md", comparison)
    print("Done. Outputs:")
    for name in ("names.md", "prediction.md", "grants.md", "comparison.md"):
        print("  " + os.path.relpath(os.path.join(folder, name), REPO).replace("\\", "/"))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("names")
    sub.add_parser("grants")
    run_parser = sub.add_parser("run")
    run_parser.add_argument("--model", default=DEFAULT_MODEL, help=f"Model for both passes (default {DEFAULT_MODEL}).")
    run_parser.add_argument("--effort", default=DEFAULT_EFFORT, help=f"Effort for both passes (default {DEFAULT_EFFORT}).")
    args = parser.parse_args()

    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    contexts, functions, declared_perms, problems = scan()
    if args.command == "names":
        print(names_report(contexts))
    elif args.command == "grants":
        print(grants_report(contexts, functions, declared_perms, problems))
    else:
        run(contexts, functions, declared_perms, problems, args.model, args.effort)


if __name__ == "__main__":
    main()

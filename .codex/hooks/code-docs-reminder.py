import json
import re
import sys
from pathlib import Path


AGENT_ROOT = Path(__file__).resolve().parent.parent
PROJECT_ROOT = AGENT_ROOT.parent
SOURCE_PATH = r"(?:[^\s\"'<>|;()]+[/\\])*Assets[/\\]_Project[/\\][^\s\"'<>|;()]+\.(?:cs|hlsl|shader|compute)"
LITERAL = r"[\"']([^\"'\r\n]+)[\"']"


def source_path(value):
    value = value.replace("\\", "/").strip()
    root = PROJECT_ROOT.as_posix().rstrip("/") + "/"
    if value.lower().startswith(root.lower()):
        value = value[len(root):]
    value = value.removeprefix("./")
    if not value.lower().startswith("assets/_project/"):
        return None
    if any(part.lower() in {"generated", "thirdparty", "third-party", "plugins"} for part in value.split("/")):
        return None
    if ".." in value.split("/") or Path(value).suffix.lower() not in {".cs", ".hlsl", ".shader", ".compute"}:
        return None
    return value


def native_paths(value):
    if isinstance(value, dict):
        for key, item in value.items():
            if key in {"file_path", "path", "target_file", "target_path", "filename"} and isinstance(item, str):
                yield item
            elif isinstance(item, (dict, list)):
                yield from native_paths(item)
    elif isinstance(value, list):
        for item in value:
            yield from native_paths(item)


def shell_paths(command):
    patterns = [
        r"(?:Set-Content|Add-Content|Out-File)\s+(?:(?:-LiteralPath|-Path|-FilePath)\s+)?" + LITERAL,
        r"(?:Set-Content|Add-Content|Out-File)\s+(?:(?:-LiteralPath|-Path|-FilePath)\s+)?(" + SOURCE_PATH + r")",
        r"(?:WriteAllText|WriteAllBytes|WriteAllLines|AppendAllText|writeFileSync|writeFile)\s*\(\s*" + LITERAL,
        r"(?:Path|PurePath)\(\s*" + LITERAL + r"\s*\)\s*\.write_(?:text|bytes)\s*\(",
        r"open\(\s*" + LITERAL + r"\s*,\s*[\"'][waxr][^\"']*\+[\"']",
        r"open\(\s*" + LITERAL + r"\s*,\s*[\"'][wax][^\"']*[\"']",
        r">{1,2}\s*[\"']?(" + SOURCE_PATH + r")",
    ]
    for pattern in patterns:
        yield from re.findall(pattern, command, re.IGNORECASE)


def changed_paths(payload):
    name = payload.get("tool_name", "").lower()
    arguments = payload.get("tool_input", {})
    values = []
    if isinstance(arguments, str):
        values.append(arguments)
    elif isinstance(arguments, dict):
        values.extend(value for key, value in arguments.items() if key in {"command", "cmd", "code", "script", "patch", "input"} and isinstance(value, str))
    paths = []
    if any(token in name for token in ("edit", "write")) and "exec" not in name:
        paths.extend(native_paths(arguments))
    for value in values:
        paths.extend(re.findall(r"^\*\*\* (?:Add File|Update File|Delete File|Move to):\s*(.+)$", value, re.MULTILINE))
        if any(token in name for token in ("bash", "powershell", "exec", "js")):
            paths.extend(shell_paths(value))
    return sorted({path for value in paths if (path := source_path(value))})


def matches_glob(path, pattern):
    expression = re.escape(pattern.replace("\\", "/"))
    expression = expression.replace(r"\*\*/", "(?:.*/)?").replace(r"\*\*", ".*").replace(r"\*", "[^/]*").replace(r"\?", "[^/]")
    return re.fullmatch(expression, path, re.IGNORECASE) is not None


def rule_links(paths):
    links = [f"{AGENT_ROOT.name}/rules/code-style.md#readability"]
    names = {Path(path).stem for path in paths}
    for rule in sorted((AGENT_ROOT / "rules").glob("*.md")):
        if rule.name == "code-style.md":
            continue
        text = rule.read_text(encoding="utf-8-sig")
        frontmatter = re.match(r"---\s*\n(.*?)\n---", text, re.DOTALL)
        if not frontmatter:
            continue
        path_list = re.search(r"(?m)^paths:\s*(.*(?:\n[ \t]+.*)*)", frontmatter.group(1))
        patterns = re.findall(r"[\"']([^\"']+)[\"']", path_list.group(1)) if path_list else []
        if not any(matches_glob(path, pattern) for path in paths for pattern in patterns):
            continue
        reference = f"{AGENT_ROOT.name}/rules/{rule.name}"
        sections = re.split(r"(?m)^## ", text)[1:]
        selected = []
        for section in sections:
            heading, _, body = section.partition("\n")
            if any(re.search(r"(?<!\w)" + re.escape(name) + r"(?!\w)", body) for name in names):
                anchor = re.sub(r"[^\w -]", "", heading.lower()).strip().replace(" ", "-")
                selected.append(reference + "#" + anchor)
        links.extend(selected or [reference])
    return links


def main():
    payload = json.load(sys.stdin)
    if not isinstance(payload, dict):
        return
    paths = changed_paths(payload)
    if not paths:
        return
    context = (
        "Default to no code comments. First consider clearer names or simpler, smaller methods within the approved scope. "
        "Keep only brief, essential WHY comments. Before changing a code contract, read its relevant agent documentation; "
        "afterward update the concise existing sections in both .codex and .claude. Do not dump comments or obvious facts into docs. "
        "Relevant sections (a file link means no exact section match): " + "; ".join(rule_links(paths))
    )
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "additionalContext": context}}))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass

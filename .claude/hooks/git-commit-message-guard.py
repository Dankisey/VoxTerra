"""Block commits with malformed subject lines.

Catch two known command-formatting mistakes.

First: PowerShell here-string syntax (@'...'@) is passed to Bash.
Bash does not unwrap it, so @ becomes part of the commit subject.
Fixing that later requires rewriting history.

Second: the subject does not start with a letter. Project commit messages
use English verbs such as Add, Fix, and Rewrite. Any other first character
suggests stray command syntax in the message.

Block the call and explain how to pass the message correctly.
"""

import json
import re
import sys

HEREDOC_LEFTOVERS = ("@'", "'@")

QUOTED_MESSAGE = re.compile(r"-m\s+(?P<quote>[\"'])(?P<message>.*?)(?P=quote)", re.DOTALL)
BARE_MESSAGE = re.compile(r"-m\s+(?P<message>[^\s\"']\S*)")
HEREDOC_BODY = re.compile(r"<<-?\s*['\"]?(?P<marker>\w+)['\"]?\s*\n(?P<body>.*)", re.DOTALL)
GIT_COMMIT = re.compile(r"\bgit\s+(?:-C\s+\S+\s+)?commit\b")
COMMAND_SEPARATOR = re.compile(r"\s(?:&&|\|\|)\s|;\s")


def first_line_of_message(command):
    """Return the first commit-message line, or None if it cannot be found.

    Read only the commit command before the next && / || / ; separator:
    -m in later commands is unrelated. A separator inside the subject truncates
    it; failing open is preferable to a false rejection. Skip quotes around
    $(cat <<'EOF' ...) so the heredoc body, not the substitution, is read.
    """
    commit = GIT_COMMIT.search(command)
    command = command[commit.end():]
    separator = COMMAND_SEPARATOR.search(command)

    if separator:
        command = command[:separator.start()]

    quoted = QUOTED_MESSAGE.search(command)
    is_substitution = quoted is not None and quoted.group("message").lstrip().startswith("$(")

    if quoted and not is_substitution:
        return quoted.group("message").strip().splitlines()[:1]

    heredoc = HEREDOC_BODY.search(command)

    if heredoc:
        for line in heredoc.group("body").splitlines():
            if line.strip():
                return [line.strip()]

    bare = BARE_MESSAGE.search(command)

    if bare:
        return [bare.group("message")]

    return None


def problem_with(command):
    for leftover in HEREDOC_LEFTOVERS:
        if leftover in command:
            return (
                "The command contains PowerShell here-string fragments ({0}). "
                "Bash does not expand them, so @ will enter the commit subject."
            ).format(" and ".join(HEREDOC_LEFTOVERS))

    lines = first_line_of_message(command)

    if not lines:
        return None

    header = lines[0]

    if not header:
        return "The commit subject is empty."

    if not header[0].isascii() or not header[0].isalpha():
        return (
            "The commit subject starts with {0}, not a Latin letter. "
            "Use an English verb: Add, Fix, Rewrite."
        ).format(header[0])

    return None


def main():
    # Use UTF-8 so Windows preserves hook diagnostics.
    sys.stdout.reconfigure(encoding="utf-8")

    try:
        payload = json.load(sys.stdin)
    except Exception:
        return

    command = (payload.get("tool_input") or {}).get("command") or ""

    if GIT_COMMIT.search(command) is None:
        return

    problem = problem_with(command)

    if not problem:
        return

    advice = (
        "Write the message as a heredoc in Bash:\n"
        "git commit -F - <<'MSG'\n"
        "Add something short\n"
        "MSG"
    )

    print(json.dumps({
        "hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "permissionDecision": "deny",
            "permissionDecisionReason": problem + "\n\n" + advice,
        }
    }, ensure_ascii=False))


if __name__ == "__main__":
    main()

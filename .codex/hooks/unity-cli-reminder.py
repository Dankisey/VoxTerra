"""Remind agents about Unity CLI before live Editor commands.

Runs as a PreToolUse hook for Bash: reads tool-call JSON from stdin and
writes a hook response or nothing to stdout.

Match command starts, not arbitrary tool text, to avoid firing on a mention
of `unity command` inside a document being written. A match must occur
where a command can start: at the start of a line or after a shell
command separator.

Unexpected errors must exit silently with code 0: a broken hook would block
every Bash call, which is not justified for a reminder.
"""

import io
import json
import os
import re
import sys

REMINDER_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "unity-cli-reminder.json")
COMMAND_PATTERN = re.compile(r"(^|[;&|(])\s*unity\s+command\b", re.MULTILINE)


def main():
    try:
        payload = json.load(sys.stdin)
    except Exception:
        return

    command = payload.get("tool_input", {}).get("command", "")

    if COMMAND_PATTERN.search(command) is None:
        return

    # Write bytes to avoid Windows console re-encoding.
    try:
        sys.stdout.buffer.write(io.open(REMINDER_PATH, "rb").read())
    except Exception:
        return


if __name__ == "__main__":
    main()

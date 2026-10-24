"""Remind agents to review animation principles before pose edits.

Runs as a PreToolUse hook: reads tool-call JSON from stdin and writes a hook
response or nothing to stdout. Matches pose and animation files: tracks,
pose recipes, composer layers, animation settings, and track assets.
Searches all input strings: file paths for edits, command text for shell
patches.

Unexpected errors must exit silently with code 0: a broken hook would block
all edits, which is not justified for a reminder.
"""

import io
import json
import os
import re
import sys

REMINDER_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "animation-reminder.json")
POSE_PATH_PATTERN = re.compile(
    r"(Presentation/Characters/|Presentation/Combat/Actions/|Presentation/Creatures/|Editor/Poses/"
    r"|MoveTracks|PoseParts|StrikeTrack|RoarTrack|Settings/Combat/Animations/|AnimationSettings)"
)


def strings_of(value):
    if isinstance(value, str):
        yield value
    elif isinstance(value, dict):
        for item in value.values():
            yield from strings_of(item)
    elif isinstance(value, list):
        for item in value:
            yield from strings_of(item)


def main():
    try:
        payload = json.load(sys.stdin)
    except Exception:
        return

    tool_input = payload.get("tool_input", {})
    touches_poses = any(POSE_PATH_PATTERN.search(text.replace("\\", "/")) for text in strings_of(tool_input))

    if touches_poses is False:
        return

    # Write bytes to avoid Windows console re-encoding.
    try:
        sys.stdout.buffer.write(io.open(REMINDER_PATH, "rb").read())
    except Exception:
        return


if __name__ == "__main__":
    main()

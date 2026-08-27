"""Подаёт памятку по Unity CLI перед вызовом команды живого редактора.

Запускается харнессом как PreToolUse-хук на Bash: на stdin приходит JSON вызова,
на stdout уходит готовый ответ хука либо ничего.

Фильтр смотрит на начало команды, а не на весь текст вызова: иначе хук срабатывал
на любое упоминание `unity command` внутри записываемого документа. Совпадением
считается только позиция, где команда действительно начинается — начало строки
или разделитель команд оболочки.

Любая неожиданность здесь обязана заканчиваться молчаливым выходом с кодом 0:
сломавшийся хук ломает каждый вызов Bash, а памятка того не стоит.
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

    # Памятка отдаётся байтами: stdout питона на Windows кодируется в системную
    # кодировку, и кириллица в ответе хука превращается в мусор.
    try:
        sys.stdout.buffer.write(io.open(REMINDER_PATH, "rb").read())
    except Exception:
        return


if __name__ == "__main__":
    main()

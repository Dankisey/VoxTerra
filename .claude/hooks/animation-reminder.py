"""Подаёт памятку о сверке с конспектом принципов анимации перед правкой поз.

Запускается харнессом как PreToolUse-хук: на stdin приходит JSON вызова, на stdout
уходит готовый ответ хука либо ничего. Срабатывает, если вызов трогает файлы поз и
анимации: дорожки и рецепты поз, слои сборщика, настройки анимации, ассеты дорожек.
Путь ищется во всех строках входа инструмента — у правки это путь файла, у патча
через оболочку — текст команды.

Любая неожиданность здесь обязана заканчиваться молчаливым выходом с кодом 0:
сломавшийся хук ломает каждую правку, а памятка того не стоит.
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
    # Обратные косые Windows сводятся к прямым, чтобы один шаблон ловил оба вида путей.
    touches_poses = any(POSE_PATH_PATTERN.search(text.replace("\\", "/")) for text in strings_of(tool_input))

    if touches_poses is False:
        return

    # Памятка отдаётся байтами: stdout питона на Windows кодируется в системную
    # кодировку, и кириллица в ответе хука превращается в мусор.
    try:
        sys.stdout.buffer.write(io.open(REMINDER_PATH, "rb").read())
    except Exception:
        return


if __name__ == "__main__":
    main()

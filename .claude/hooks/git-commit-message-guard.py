"""Не даёт закоммитить с испорченным заголовком.

Ловит две ошибки, на которых уже наступали.

Первая: сообщение собрано PowerShell-синтаксисом here-string (@'...'@), а команда
запущена через Bash. Кавычки-обёртки не разворачиваются, и символ @ попадает прямо
в заголовок коммита. Такое чинится только переписыванием истории.

Вторая: заголовок начинается не с буквы. В этом проекте сообщения коммитов
английские и начинаются с глагола — «Add», «Fix», «Rewrite». Всё остальное в первой
позиции означает, что в текст затесался мусор.

Хук блокирует вызов и объясняет, как собрать сообщение правильно.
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
    """Возвращает первую строку сообщения коммита или None, если её не видно.

    Смотрит только саму команду commit, до следующего && / || / ;: -m соседних команд
    к коммиту не относится. Разделитель внутри заголовка обрежет его, и хук промолчит —
    это лучше ложного запрета. Кавычки вокруг $(cat <<'EOF' ...) пропускаются к heredoc:
    иначе заголовком считалась бы сама подстановка.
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
                "В команде остались куски PowerShell here-string ({0}). "
                "Через Bash они не разворачиваются, и символ @ попадёт в заголовок коммита."
            ).format(" и ".join(HEREDOC_LEFTOVERS))

    lines = first_line_of_message(command)

    if not lines:
        return None

    header = lines[0]

    if not header:
        return "Заголовок коммита пустой."

    if not header[0].isascii() or not header[0].isalpha():
        return (
            "Заголовок коммита начинается с «{0}», а не с буквы латиницы. "
            "Ожидается английский глагол: Add, Fix, Rewrite."
        ).format(header[0])

    return None


def main():
    # Консоль Windows по умолчанию не UTF-8, и объяснение на русском доехало бы
    # до модели крокозябрами.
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
        "Собери сообщение heredoc'ом прямо в Bash:\n"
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

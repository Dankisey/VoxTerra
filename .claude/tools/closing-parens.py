"""Переносит закрывающую скобку многострочного вызова или сигнатуры на свою строку.

Только вызовы, конструкторы и сигнатуры (перед '(' стоит имя, '>' или ']'), не условия if/while/for.
Скобка после '}' (лямбда-блок) не трогается. Режим --dry печатает статистику и примеры.
"""
import re
import sys
import glob

KEYWORDS = {'if', 'while', 'for', 'foreach', 'switch', 'using', 'catch', 'lock', 'return', 'when', 'in', 'is', 'await', 'throw', 'else', 'case', 'fixed'}


def scan(text):
    """Возвращает список пар (open_index, close_index) для скобок-вызовов, пропуская строки и комментарии."""
    pairs = []
    stack = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ''
        if c == '/' and nxt == '/':
            j = text.find('\n', i)
            i = n if j < 0 else j
            continue
        if c == '/' and nxt == '*':
            j = text.find('*/', i + 2)
            i = n if j < 0 else j + 2
            continue
        if c == '@' and nxt == '"':
            i += 2
            while i < n:
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    break
                i += 1
            i += 1
            continue
        if c == '$' and nxt == '"':
            i += 1
            continue
        if c == '"':
            i += 1
            while i < n and text[i] != '"':
                if text[i] == '\\':
                    i += 1
                i += 1
            i += 1
            continue
        if c == "'":
            i += 1
            while i < n and text[i] != "'":
                if text[i] == '\\':
                    i += 1
                i += 1
            i += 1
            continue
        if c == '(':
            stack.append(i)
        elif c == ')':
            if stack:
                pairs.append((stack.pop(), i))
        i += 1
    return pairs


def is_call(text, open_index):
    j = open_index - 1
    while j >= 0 and text[j] in ' \t':
        j -= 1
    if j < 0:
        return False
    ch = text[j]
    if ch in '>]':
        return True
    if not (ch.isalnum() or ch == '_'):
        return False
    k = j
    while k >= 0 and (text[k].isalnum() or text[k] == '_'):
        k -= 1
    word = text[k + 1:j + 1]
    return word not in KEYWORDS


def line_start(text, index):
    return text.rfind('\n', 0, index) + 1


def indent_of(text, index):
    start = line_start(text, index)
    end = start
    while end < len(text) and text[end] in ' \t':
        end += 1
    return text[start:end]


def violations(text):
    found = []
    for open_index, close_index in scan(text):
        if '\n' not in text[open_index:close_index]:
            continue
        if is_call(text, open_index) is False:
            continue
        start = line_start(text, close_index)
        before = text[start:close_index]
        if before.strip() == '' or set(before.strip()) <= {')'}:
            continue
        if before.rstrip().endswith('}'):
            continue
        found.append((open_index, close_index))

    # Внешняя скобка, закрытая сразу за внутренней и открытая на той же строке, уезжает вместе с ней: '));'.
    by_close = {close: open_ for open_, close in found}
    kept = []
    for open_index, close_index in found:
        inner_open = by_close.get(close_index - 1)
        opens_on_same_line = inner_open is not None and line_start(text, inner_open) == line_start(text, open_index)
        if opens_on_same_line:
            continue
        kept.append((open_index, close_index))
    return kept


def fix(text):
    found = violations(text)
    # правим с конца, чтобы индексы начал не съезжали
    for open_index, close_index in sorted(found, key=lambda pair: pair[1], reverse=True):
        indent = indent_of(text, open_index)
        head = text[:close_index].rstrip(' \t')
        text = head + '\n' + indent + text[close_index:]
    return text, len(found)


def main():
    dry = '--dry' in sys.argv
    files = [a for a in sys.argv[1:] if a != '--dry']
    paths = []
    for pattern in files:
        paths.extend(glob.glob(pattern, recursive=True))
    total = 0
    for path in sorted(paths):
        text = open(path, encoding='utf-8-sig').read()
        fixed, count = fix(text)
        if count == 0:
            continue
        total += count
        if dry:
            print(count, path)
        else:
            open(path, 'w', encoding='utf-8').write(fixed)
    print('TOTAL', total)


if __name__ == '__main__':
    main()

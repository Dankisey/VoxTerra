"""Запись файла MagicaVoxel .vox: одна модель с размером, вокселями и палитрой.

Формат у всех генераторов один, различаются только рецепты геометрии и палитры —
они остаются в своих скриптах. Модуль ничего не делает при импорте.

Ловушка формата: индекс цвета вокселя начинается с единицы, а запись палитры RGBA —
с нуля, поэтому цвет с индексом i лежит в записи i - 1.
"""

import struct

VERSION = 150
PALETTE_SIZE = 256
WHITE = (255, 255, 255, 255)


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def palette_with(colors_by_index):
    """Полная палитра RGBA: белая, кроме заданных цветов. Ключ — индекс цвета вокселя, с единицы."""
    palette = [WHITE] * PALETTE_SIZE

    for index, color in colors_by_index.items():
        palette[index - 1] = color

    return palette


def size_of(voxels):
    """Габарит модели по занятым клеткам: наибольшая координата + 1 по каждой оси."""
    return tuple(max(point[axis] for point in voxels) + 1 for axis in range(3))


def write_vox(path, size, records, palette):
    """records: (x, y, z, индекс цвета) в осях файла; palette: 256 цветов RGBA."""
    body = chunk(b"SIZE", struct.pack("<iii", *size))
    body += chunk(b"XYZI", struct.pack("<i", len(records)) + b"".join(bytes(record) for record in records))
    body += chunk(b"RGBA", b"".join(bytes(color) for color in palette))

    with open(path, "wb") as file:
        file.write(b"VOX " + struct.pack("<i", VERSION) + chunk(b"MAIN", b"", body))

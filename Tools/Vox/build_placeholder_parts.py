# Общие помощники для генераторов болванок в формате .vox: запись файла и сплошной брусок.
#
# Раньше этот скрипт рисовал болванки частей игрока. С 2026-09-29 части игрока рисует
# Tools/Vox/build_character_parts.py, и болванки отсюда убраны: запуск ради них затёр бы
# настоящие части. Остались помощники, которыми пользуется build_quadruped_parts.py.
#
# Воксель части — 1/16 блока = 0.0625 м. Оси файла: X вправо, Y вглубь, Z вверх.
# Палитра — белый и тёмный: цвет части задаёт тонировка, а белый воксель даёт ровно её.

import os
import struct

VOXEL = 0.0625
OUTPUT_DIR = "Assets/_Project/Art/Parts"

WHITE = (255, 255, 255, 255)
DARK = (60, 60, 70, 255)

COLOR_WHITE = 1
COLOR_DARK = 2


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def write_vox(path, size, voxels):
    size_chunk = chunk(b"SIZE", struct.pack("<iii", size[0], size[1], size[2]))
    voxel_chunk = chunk(b"XYZI", struct.pack("<i", len(voxels)) + b"".join(bytes(v) for v in voxels))

    palette = [WHITE] * 256
    # Запись i файла — это цвет с индексом i + 1.
    palette[COLOR_WHITE - 1] = WHITE
    palette[COLOR_DARK - 1] = DARK
    palette_chunk = chunk(b"RGBA", b"".join(bytes(c) for c in palette))

    data = b"VOX " + struct.pack("<i", 150) + chunk(b"MAIN", b"", size_chunk + voxel_chunk + palette_chunk)

    with open(path, "wb") as file:
        file.write(data)

    return len(voxels)


def box(size, color=COLOR_WHITE):
    voxels = []

    for x in range(size[0]):
        for y in range(size[1]):
            for z in range(size[2]):
                voxels.append((x, y, z, color))

    return voxels

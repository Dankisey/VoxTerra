# Генерирует модели оружия вехи M5 в формате .vox — катану, ножны, лук, колчан и стрелу.
#
# Запуск из корня репозитория:  python Tools/Vox/build_weapon_models.py
#
# Оружие рисуется вдвое мельче тела: кратность Double, воксель 0.03125 м. Тело набрано
# базовым вокселем 0.0625 м, и клинок в один такой воксель толщиной выглядел бы бревном.
# Кратность обязана быть целой, поэтому именно 2, а не «чуть тоньше».
#
# Оси файла: X вправо, Y вглубь, Z вверх. Импортёр переставляет Y и Z, поэтому длинная ось
# модели (Z в файле) становится Y в Unity — то есть все пять моделей смотрят «вверх».
# На этом стоит и стрела: presentation доворачивает её через FromToRotation(Vector3.up, v).
#
# Пивоты моделей заданы в .vox.meta, а не здесь: у катаны и лука это точка хвата,
# у остальных — центр. Меняешь габариты — пересчитай пивот в мете.

import os
import struct

VOXEL = 0.03125
OUTPUT_DIR = "Assets/_Project/Art/Weapons"

PALETTE = {
    1: (205, 210, 220, 255),  # сталь: клинок, наконечник, оковка
    2: (38, 38, 46, 255),     # тёмное: оплётка рукояти, лак ножен, тетива, оперение
    3: (150, 105, 62, 255),   # дерево: плечи лука, древко стрелы
    4: (112, 78, 46, 255),    # кожа: рукоять лука, колчан
    5: (198, 160, 72, 255),   # латунь: цуба, кольца
}

STEEL = 1
DARK = 2
WOOD = 3
LEATHER = 4
BRASS = 5


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def write_vox(path, size, voxels):
    size_chunk = chunk(b"SIZE", struct.pack("<iii", size[0], size[1], size[2]))
    voxel_chunk = chunk(b"XYZI", struct.pack("<i", len(voxels)) + b"".join(bytes(v) for v in voxels))

    palette = [(255, 255, 255, 255)] * 256

    # Запись i файла — это цвет с индексом i + 1.
    for index, color in PALETTE.items():
        palette[index - 1] = color

    palette_chunk = chunk(b"RGBA", b"".join(bytes(c) for c in palette))
    data = b"VOX " + struct.pack("<i", 150) + chunk(b"MAIN", b"", size_chunk + voxel_chunk + palette_chunk)

    with open(path, "wb") as file:
        file.write(data)

    return len(voxels)


def fill(voxels, x_range, y_range, z_range, color):
    for x in x_range:
        for y in y_range:
            for z in z_range:
                voxels[(x, y, z)] = color


def katana():
    # Хват 8, цуба 1, клинок 18 = 27 вокселей = 0.844 м. Клинок в один воксель толщиной
    # (0.031 м) и три вглубь — плоский, как и положено односторонней катане.
    voxels = {}

    fill(voxels, range(1, 3), range(1, 4), range(0, 8), DARK)      # рукоять
    fill(voxels, range(0, 4), range(0, 5), range(8, 9), BRASS)     # цуба
    fill(voxels, range(1, 2), range(1, 4), range(9, 27), STEEL)    # клинок
    fill(voxels, range(2, 3), range(1, 4), range(9, 26), STEEL)    # обух

    return (4, 5, 27), voxels


def sheath():
    # Ножны на воксель длиннее клинка и на воксель шире: клинок обязан в них влезать.
    voxels = {}

    fill(voxels, range(0, 3), range(0, 5), range(0, 19), DARK)
    fill(voxels, range(0, 3), range(0, 5), range(18, 19), BRASS)   # оковка устья
    fill(voxels, range(0, 3), range(0, 5), range(0, 1), BRASS)     # оковка наконечника

    return (3, 5, 19), voxels


def bow():
    # Плечи выгнуты от игрока, тетива идёт прямой линией между концами. Высота 30
    # вокселей = 0.938 м — чуть больше половины роста персонажа.
    height = 30
    depth = 5
    voxels = {}
    middle = (height - 1) * 0.5

    for z in range(height):
        share = (z - middle) / middle
        offset = int(round((depth - 1) * (1.0 - share * share)))
        color = LEATHER if abs(z - middle) < 3.5 else WOOD

        fill(voxels, range(0, 2), range(offset, offset + 1), range(z, z + 1), color)

    fill(voxels, range(0, 1), range(0, 1), range(0, height), DARK)  # тетива

    return (2, depth, height), voxels


def quiver():
    # Тубус на пять вокселей в сечении и 14 в высоту, из него торчат три оперённых конца.
    voxels = {}

    fill(voxels, range(0, 5), range(0, 5), range(0, 14), LEATHER)
    fill(voxels, range(0, 5), range(0, 5), range(13, 14), DARK)     # горловина
    fill(voxels, range(0, 5), range(0, 5), range(0, 1), DARK)       # дно

    for x, y in ((1, 1), (3, 1), (2, 3)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(14, 18), WOOD)
        fill(voxels, range(x, x + 1), range(y, y + 1), range(17, 19), DARK)

    return (5, 5, 19), voxels


def arrow():
    # Древко 0.5 м, наконечник и оперение по краям. Длинная ось — Z файла, то есть Y Unity.
    voxels = {}

    fill(voxels, range(1, 2), range(1, 2), range(0, 17), WOOD)
    fill(voxels, range(0, 3), range(0, 3), range(17, 19), STEEL)    # наконечник
    fill(voxels, range(0, 3), range(1, 2), range(1, 5), DARK)       # оперение
    fill(voxels, range(1, 2), range(0, 3), range(1, 5), DARK)

    return (3, 3, 19), voxels


MODELS = {
    "Katana": katana,
    "Sheath": sheath,
    "Bow": bow,
    "Quiver": quiver,
    "Arrow": arrow,
}


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    for name, builder in MODELS.items():
        size, voxels = builder()
        path = os.path.join(OUTPUT_DIR, name + ".vox")
        packed = [(x, y, z, color) for (x, y, z), color in sorted(voxels.items())]
        count = write_vox(path, size, packed)

        print("WEAPON %s size=%s voxels=%d meters=%.4f x %.4f x %.4f"
              % (name, size, count, size[0] * VOXEL, size[2] * VOXEL, size[1] * VOXEL))


main()

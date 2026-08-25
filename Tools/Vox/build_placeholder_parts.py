# Генерирует болванки частей тела в формате .vox — временный арт до настоящего.
#
# Запуск из корня репозитория:  python Tools/Vox/build_placeholder_parts.py
#
# Это заглушки, а не арт. Их смысл — дать шагу 4 плана 06 что вешать на кости, чтобы
# сборку персонажа можно было увидеть и померить до того, как части нарисованы руками
# в MagicaVoxel. Настоящая часть просто ложится поверх файла с тем же именем.
#
# Воксель части — 1/16 блока = 0.0625 м. Оси файла: X вправо, Y вглубь, Z вверх.
# Почти всё белое: цвет части задаёт тонировка, а белый воксель даёт ровно её.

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


def head():
    # 10 вширь, 9 вглубь, 10 вверх = 0.625 x 0.5625 x 0.625 м. Это 37% роста — голова
    # заметно больше нормальной, ровно как просит мультяшный силуэт.
    return (10, 9, 10), box((10, 9, 10))


def torso():
    # Высота 12 вокселей = 0.75 м. Считается не от отрезка Hips→UpperChest (он короче,
    # 0.4375 м), а от расстояния между тазом и низом головы: 1.0625 - 0.3125 = 0.75 м.
    # Торс стоит пивотом на тазу, и мешу надо дотянуться до головы, иначе между ними
    # видна щель. Обе высоты в арматуре кратны вокселю, поэтому здесь ровное число.
    return (8, 5, 12), box((8, 5, 12))


def hand():
    return (3, 3, 3), box((3, 3, 3))


def foot():
    # 3 вширь, 5 вдоль, 2 ввысь. Крепление — щиколотка, она сверху и ближе к пятке.
    return (3, 5, 2), box((3, 5, 2))


def face():
    # Пластина в один воксель толщиной с двумя тёмными глазами. Четыре вокселя ввысь
    # на голове в десять: офсет в каталоге сажает её ровно по центру лица.
    size = (6, 1, 4)
    voxels = box(size)
    eyes = {(1, 0, 2), (4, 0, 2)}

    return size, [(x, y, z, COLOR_DARK if (x, y, z) in eyes else COLOR_WHITE) for (x, y, z, _) in voxels]


PARTS = {
    "Head": head,
    "Torso": torso,
    "HandLeft": hand,
    "HandRight": hand,
    "FootLeft": foot,
    "FootRight": foot,
    "Face": face,
}


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    for name, builder in PARTS.items():
        size, voxels = builder()
        path = os.path.join(OUTPUT_DIR, name + ".vox")
        count = write_vox(path, size, voxels)

        print("PART %s size=%s voxels=%d meters=%.4f x %.4f x %.4f"
              % (name, size, count, size[0] * VOXEL, size[2] * VOXEL, size[1] * VOXEL))


main()

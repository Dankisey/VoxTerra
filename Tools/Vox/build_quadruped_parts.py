# Генерирует болванки частей тела четвероногого в формате .vox — временный арт до настоящего.
#
# Запуск из корня репозитория:  python Tools/Vox/build_quadruped_parts.py
#
# Смысл тот же, что у болванок персонажа: дать шагу 4 вехи M6 что вешать на кости, чтобы
# походку четвероногого можно было увидеть глазами. Настоящая часть ложится поверх файла
# с тем же именем.
#
# Воксель — 1/16 блока = 0.0625 м. Оси файла: X вправо, Y вглубь (в Unity это Z, то есть
# вперёд), Z вверх. Габариты согласованы с Tools/Blender/build_quadruped_rig.py:
# торс накрывает оба пояса, голова сидит на кости Head, стопа ложится подошвой в ноль.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

from build_placeholder_parts import VOXEL, COLOR_DARK, COLOR_WHITE, box, write_vox

OUTPUT_DIR = "Assets/_Project/Art/Parts/Quadruped"


def torso():
    # 8 вширь, 22 вдоль, 6 ввысь = 0.5 x 1.375 x 0.375 м. Пояса стоят в полуметре от корня,
    # и торс выходит за каждый ещё на 3 вокселя — иначе ноги торчат из-под самого края.
    return (8, 22, 6), box((8, 22, 6))


def head():
    # 6 x 7 x 6. Глаза — два тёмных вокселя на передней грани: без них не видно,
    # куда существо смотрит.
    size = (6, 7, 6)
    eyes = {(1, 6, 3), (4, 6, 3)}

    return size, [(x, y, z, COLOR_DARK if (x, y, z) in eyes else COLOR_WHITE) for (x, y, z, _) in box(size)]


def foot():
    # 4 x 4 x 2. Крепление — щиколотка, центр верхней грани.
    return (4, 4, 2), box((4, 4, 2))


def tail():
    return (2, 6, 2), box((2, 6, 2))


PARTS = {
    "QuadrupedTorso": torso,
    "QuadrupedHead": head,
    "QuadrupedFoot": foot,
    "QuadrupedTail": tail,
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

# Генерирует болванки частей крылатого (летучая мышь) в формате .vox — временный арт до настоящего.
#
# Запуск из корня репозитория:  python Tools/Vox/build_winged_parts.py
#
# Смысл тот же, что у болванок четвероногого: дать шагу 5 вехи M6 что вешать на кости.
# Настоящая часть ложится поверх файла с тем же именем.
#
# Воксель — 1/16 блока = 0.0625 м. Оси файла: X вправо, Y вглубь (в Unity это Z, вперёд),
# Z вверх. Габариты согласованы с Tools/Blender/build_winged_rig.py.
#
# Перепонка крыла — пластина толщиной в воксель, по одной на кость крыла. Кость идёт по её
# передней кромке, а точка крепления стоит на внутреннем переднем углу: взмах поворачивает
# кость вокруг оси вперёд через её начало, и соседние пластины гнутся по общей кромке,
# не расходясь. Точки крепления (Custom) выставлены в .meta каждой пластины и считаются
# в вокселях осей Unity; правишь размер пластины — правь и их.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

from build_placeholder_parts import VOXEL, COLOR_DARK, COLOR_WHITE, box, write_vox

OUTPUT_DIR = "Assets/_Project/Art/Parts/Winged"


def torso():
    # 5 вширь, 8 вдоль, 4 ввысь = 0.3125 x 0.5 x 0.25 м: от крупа до груди.
    return (5, 8, 4), box((5, 8, 4))


def head():
    # 5 x 5 x 5, сверху два уха по два вокселя, спереди глаза: без них не видно, куда смотрит.
    size = (5, 5, 7)
    eyes = {(1, 4, 3), (3, 4, 3)}
    voxels = [(x, y, z, COLOR_DARK if (x, y, z) in eyes else COLOR_WHITE) for (x, y, z, _) in box((5, 5, 5))]

    for ear_x in (0, 4):
        for z in (5, 6):
            voxels.append((ear_x, 2, z, COLOR_WHITE))

    return size, voxels


def foot():
    return (2, 2, 1), box((2, 2, 1))


def membrane(length, inner_depth, outer_depth, is_left):
    # Пластина вдоль кости: у внутреннего края глубина inner_depth, к внешнему сходит
    # к outer_depth. Передняя кромка — y = depth - 1, то есть задний край уходит назад.
    depth = max(inner_depth, outer_depth)
    voxels = []

    for step in range(length):
        share = step / max(length - 1, 1)
        column_depth = round(inner_depth + (outer_depth - inner_depth) * share)
        x = length - 1 - step if is_left else step

        for y in range(depth - column_depth, depth):
            voxels.append((x, y, 0, COLOR_WHITE))

    return (length, depth, 1), voxels


# Длины — отрезки костей крыла в вокселях: плечо 6, предплечье 7, кисть 5.
WINGS = {
    "Upper": (6, 8, 8),
    "Lower": (7, 8, 6),
    "Tip": (5, 6, 1),
}


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    parts = {
        "WingedTorso": torso(),
        "WingedHead": head(),
        "WingedFoot": foot(),
    }

    for name, (length, inner, outer) in WINGS.items():
        parts["WingedWing" + name + "Left"] = membrane(length, inner, outer, True)
        parts["WingedWing" + name + "Right"] = membrane(length, inner, outer, False)

    for name, (size, voxels) in parts.items():
        path = os.path.join(OUTPUT_DIR, name + ".vox")
        count = write_vox(path, size, voxels)

        print("PART %s size=%s voxels=%d meters=%.4f x %.4f x %.4f"
              % (name, size, count, size[0] * VOXEL, size[2] * VOXEL, size[1] * VOXEL))


main()

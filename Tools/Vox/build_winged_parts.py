# Генерирует части крылатого (летучая мышь, по мотивам крупной фруктовой — «летучей лисы») в формате .vox.
#
# Запуск из корня репозитория:  python Tools/Vox/build_winged_parts.py
#
# Детализация — Double: воксель 1/32 блока = 0.03125 м, вдвое мельче частей персонажа. Цвета запечены
# в сами воксели, тонировка частей в виде белая. Оси файла: X вправо, Y вглубь (в Unity это Z, вперёд),
# Z вверх. Габариты согласованы с Tools/Blender/build_winged_rig.py.
#
# Что взято с референсов (разбор — .claude/docs/locomotion-debug-log.md, «Крылатое по референсам»):
# - крыло — рука с пальцами: перепонка натянута веером из трёх пальцев от запястья, задний край
#   провисает между их концами, на запястье коготь большого пальца;
# - перепонка тёмная и у заднего края светлее и краснее — так она выглядит на просвет;
# - у летучей лисы лисья морда, большие глаза, закруглённые уши и рыжая «мантия» на загривке;
# - между задними лапами натянута своя перепонка.
#
# Перепонка — пластина толщиной в воксель, по одной на кость крыла. Кость идёт по её передней
# кромке, точка крепления — на внутреннем переднем углу: взмах поворачивает кость вокруг оси вперёд
# через её начало, и соседние пластины гнутся по общей кромке. Пластины соседних костей сдвинуты
# по высоте на доли вокселя, чтобы при складывании перекрытие не мерцало.
#
# Точки крепления и детализацию скрипт вписывает в .meta сам — руками их не правят: размер части
# и её точка крепления меняются только вместе.

import math
import os
import re
import struct

OUTPUT_DIR = "Assets/_Project/Art/Parts/Winged"
DETAIL_DOUBLE = 2

# Палитра: индекс файла -> цвет. Индекс 0 в .vox означает «пусто».
PALETTE = {
    "fur_dark": (40, 28, 24),
    "fur_dark_2": (52, 37, 31),
    "fur_belly": (98, 72, 54),
    "mantle": (200, 132, 54),
    "mantle_2": (172, 106, 40),
    "face": (60, 42, 34),
    "snout": (74, 52, 42),
    "nose": (22, 16, 16),
    "eye": (8, 6, 8),
    "eye_light": (240, 240, 235),
    "ear": (46, 33, 29),
    "ear_inner": (156, 94, 82),
    "membrane": (40, 28, 28),
    "membrane_edge": (98, 54, 45),
    "membrane_rim": (140, 76, 60),
    "finger": (88, 66, 55),
    "arm": (52, 38, 33),
    "claw": (220, 208, 186),
    "claw_tip": (70, 60, 52),
}
COLOR_INDEX = {name: index + 1 for index, name in enumerate(PALETTE)}


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def write_vox(path, voxels):
    """voxels: словарь (x, y, z) -> имя цвета, координаты файла. Размер — по габариту."""
    size = tuple(max(point[axis] for point in voxels) + 1 for axis in range(3))
    records = b"".join(bytes((x, y, z, COLOR_INDEX[color])) for (x, y, z), color in sorted(voxels.items()))

    palette = [(255, 255, 255, 255)] * 256
    for name, index in COLOR_INDEX.items():
        palette[index - 1] = PALETTE[name] + (255,)

    body = chunk(b"SIZE", struct.pack("<iii", *size))
    body += chunk(b"XYZI", struct.pack("<i", len(voxels)) + records)
    body += chunk(b"RGBA", b"".join(bytes(color) for color in palette))

    with open(path, "wb") as file:
        file.write(b"VOX " + struct.pack("<i", 150) + chunk(b"MAIN", b"", body))

    return size


def cell_noise(x, y, z):
    """Детерминированный шум клетки в [0, 1): целочисленное перемешивание, без полос по осям."""
    value = (x * 374761393 + y * 668265263 + z * 2147483647) & 0xFFFFFFFF
    value = ((value ^ (value >> 13)) * 1274126177) & 0xFFFFFFFF
    value ^= value >> 16
    return (value % 10007) / 10007.0


def dithered(x, y, z, first, second, share=0.35):
    """Шум меха: одна и та же клетка всегда одного цвета."""
    return second if cell_noise(x, y, z) < share else first


def ellipsoid(center, radii):
    cx, cy, cz = center
    rx, ry, rz = radii
    cells = []

    for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for z in range(int(cz - rz) - 1, int(cz + rz) + 2):
                dx = (x + 0.5 - cx) / rx
                dy = (y + 0.5 - cy) / ry
                dz = (z + 0.5 - cz) / rz

                if dx * dx + dy * dy + dz * dz <= 1.0:
                    cells.append((x, y, z))

    return cells


# ---------------------------------------------------------------- тело и голова


def torso():
    # Яйцо 9 x 16 x 8 вокселей = 0.28 x 0.5 x 0.25 м, грудь шире крупа. Файл: X вширь, Y вдоль (перёд — большие Y).
    voxels = {}

    for x, y, z in ellipsoid((4.5, 8.0, 4.0), (4.5, 8.0, 4.0)):
        if x < 0 or y < 0 or z < 0:
            continue

        forward = y / 15.0
        is_belly = z <= 2
        is_mantle = forward > 0.6 and z >= 2

        if is_mantle:
            color = dithered(x, y, z, "mantle", "mantle_2", 0.25)
        elif is_belly:
            color = dithered(x, y, z, "fur_belly", "fur_dark_2", 0.2)
        else:
            color = dithered(x, y, z, "fur_dark", "fur_dark_2")

        voxels[(x, y, z)] = color

    # Крепление — голова кости Spine: в 2 вокселях позади середины тела, на её высоте.
    pivot_unity = (4.5, 4.0, 6.0)

    return voxels, pivot_unity


def head():
    # Череп 7 x 6 x 6, лисья морда 2 x 4 x 3 вперёд, уши 3 x 2 x 5. Центр черепа в файле — (5.5, 4, 4).
    voxels = {}
    skull_center = (5.5, 4.0, 4.0)

    for x, y, z in ellipsoid(skull_center, (3.9, 3.4, 3.4)):
        is_back = y < 3
        voxels[(x, y, z)] = dithered(x, y, z, "mantle", "mantle_2") if is_back else dithered(x, y, z, "face", "fur_dark_2", 0.25)

    # Морда: сужается к носу, нос тёмный сверху на кончике.
    for y in range(6, 10):
        half_width = 1
        top = 3 if y < 8 else 2

        for x in range(6 - half_width, 5 + half_width + 1):
            for z in range(1, top + 1):
                voxels[(x, y, z)] = "snout"

    for x in (5, 6):
        voxels[(x, 9, 2)] = "nose"

    # Глаза крупные и тёмные, с бликом сверху снаружи — без блика глаз не читается живым.
    # Кладутся на поверхность морды: в самую переднюю клетку черепа на своих x и z.
    for eye_columns, light_x in (((3, 4), 3), ((7, 8), 8)):
        for x in eye_columns:
            for z in (3, 4):
                front_y = max(y for (cx, y, cz) in voxels if cx == x and cz == z)
                voxels[(x, front_y, z)] = "eye_light" if (x == light_x and z == 4) else "eye"

    # Уши: закруглённые сверху, внутренняя сторона розовато-бурая и смотрит вперёд.
    for ear_x, outward in ((2, -1), (8, 1)):
        for level in range(5):
            z = 6 + level
            width = 3 if level < 3 else (2 if level < 4 else 1)
            shift = outward if level >= 3 else 0

            for step in range(width):
                x = ear_x + shift + (step if outward > 0 else -step)

                voxels[(x, 3, z)] = "ear"
                voxels[(x, 4, z)] = "ear_inner" if (step == 1 or width == 1) and level < 4 else "ear"

    # Уши выходят за череп влево — весь рисунок сдвигается так, чтобы координаты файла были неотрицательны.
    shift = -min(x for (x, _, _) in voxels)
    shifted = {(x + shift, y, z): color for (x, y, z), color in voxels.items()}

    # Крепление — голова кости Head: чуть ниже и позади центра черепа.
    pivot_unity = (skull_center[0] + shift, skull_center[2] - 1.0, skull_center[1] - 2.5)

    return shifted, pivot_unity


def foot():
    # Стопа 3 x 4 x 1 с тремя светлыми коготками спереди.
    voxels = {}

    for x in range(3):
        for y in range(3):
            voxels[(x, y, 0)] = "fur_dark"

        voxels[(x, 3, 0)] = "claw"

    return voxels, (1.5, 1.0, 1.5)


def leg_rod():
    # Голень или бедро: брусок 2 x 2 x 4, крепление — верх, на суставе.
    voxels = {(x, y, z): "fur_dark" for x in range(2) for y in range(2) for z in range(4)}

    return voxels, (1.0, 4.0, 1.0)


# ---------------------------------------------------------------- перепонки


def point_in_polygon(point, polygon):
    x, y = point
    inside = False

    for index in range(len(polygon)):
        x1, y1 = polygon[index]
        x2, y2 = polygon[(index + 1) % len(polygon)]

        if (y1 > y) != (y2 > y):
            crossing = x1 + (y - y1) * (x2 - x1) / (y2 - y1)

            if x < crossing:
                inside = not inside

    return inside


def bowed(start, end, sagitta, samples=8):
    """Точки провисающего края от start до end: середина уведена к запястью на sagitta."""
    (x1, y1), (x2, y2) = start, end
    mid_x, mid_y = (x1 + x2) / 2.0, (y1 + y2) / 2.0
    length = math.hypot(x2 - x1, y2 - y1)
    normal_x, normal_y = -(y2 - y1) / length, (x2 - x1) / length

    # Провис — внутрь плоскости, к передней кромке.
    if normal_y > 0:
        normal_x, normal_y = -normal_x, -normal_y

    points = []

    for step in range(1, samples):
        t = step / samples
        bend = sagitta * 4.0 * t * (1.0 - t)
        x = x1 + (x2 - x1) * t + normal_x * bend
        y = y1 + (y2 - y1) * t + normal_y * bend
        points.append((x, y))

    return points


def line_cells(start, end):
    (x1, y1), (x2, y2) = start, end
    steps = int(max(abs(x2 - x1), abs(y2 - y1)) * 2) + 1

    return {(int(round(x1 + (x2 - x1) * s / steps)), int(round(y1 + (y2 - y1) * s / steps))) for s in range(steps + 1)}


def membrane(outline, trailing, length, fingers, has_arm, has_thumb):
    """Пластина крыла в координатах (u — от тела вдоль кости, v — назад от передней кромки).

    Возвращает воксели правой пластины в осях файла; левую зеркалит mirrored().
    Слои по высоте файла: 0 — пальцы снизу, 1 — перепонка, 2 — мех руки поверх передней кромки.
    """
    polygon = outline
    depth = int(math.ceil(max(v for _, v in polygon))) + 1
    thumb_rows = 2 if has_thumb else 0
    front = depth - 1 + thumb_rows
    cells = {}
    finger_cells = set()

    for finger in fingers:
        finger_cells |= line_cells((0, 0), finger)

    for u in range(length):
        for v in range(depth):
            if point_in_polygon((u + 0.5, v + 0.5), polygon) is False:
                continue

            distance_to_edge = polyline_distance((u + 0.5, v + 0.5), trailing)

            if distance_to_edge < 1.0:
                color = "membrane_rim"
            elif distance_to_edge < 2.5:
                color = "membrane_edge"
            else:
                color = "membrane"

            cells[(u, front - v, 1)] = color

    for u, v in finger_cells:
        if 0 <= u < length and (u, front - v, 1) in cells:
            cells[(u, front - v, 1)] = "finger"
            cells[(u, front - v, 0)] = "finger"

    if has_arm:
        for u in range(length):
            for v in (0, 1):
                cells[(u, front - v, 1)] = "arm"
                cells[(u, front - v, 2)] = "arm"

    if has_thumb:
        # Коготь большого пальца торчит вперёд с запястья: светлый, с тёмным кончиком.
        cells[(0, front + 1, 1)] = "claw"
        cells[(1, front + 1, 1)] = "claw"
        cells[(1, front + 2, 1)] = "claw_tip"

    return cells, front


def polyline_distance(point, polyline):
    """Расстояние до заднего края. Стыки с соседними костями и передняя кромка краем на просвет не считаются."""
    px, py = point
    best = float("inf")

    for index in range(len(polyline) - 1):
        x1, y1 = polyline[index]
        x2, y2 = polyline[index + 1]
        dx, dy = x2 - x1, y2 - y1
        length_squared = dx * dx + dy * dy
        t = 0.0 if length_squared == 0 else max(0.0, min(1.0, ((px - x1) * dx + (py - y1) * dy) / length_squared))
        best = min(best, math.hypot(px - (x1 + dx * t), py - (y1 + dy * t)))

    return best


def mirrored(cells, length):
    return {(length - 1 - u, y, z): color for (u, y, z), color in cells.items()}


def upper_wing():
    # Плечо: 12 вокселей вдоль кости. Хорда у тела 23 (0.72 м — до лодыжек), к локтю 19.
    trailing = [(12, 19)] + bowed((12, 19), (0, 23), 2.0) + [(0, 23)]
    outline = [(0, 0), (12, 0)] + trailing
    return outline, trailing, 12, [], True, False


def lower_wing():
    # Предплечье: 14 вокселей. Хорда у локтя 19, у запястья 16 — там начинается пятый палец.
    trailing = [(14, 16)] + bowed((14, 16), (0, 19), 3.0) + [(0, 19)]
    outline = [(0, 0), (14, 0)] + trailing
    return outline, trailing, 14, [], True, False


def hand_wing():
    # Кисть: пальцы длиннее кости и уходят на 20 вокселей (0.625 м) от запястья.
    # Третий палец — по передней кромке к кончику, четвёртый — назад наружу, пятый — назад к телу.
    tip, fourth, fifth, inner = (19, 1), (16, 10), (8, 16), (0, 16)
    trailing = [tip] + bowed(tip, fourth, 2.5) + [fourth]
    trailing += bowed(fourth, fifth, 2.5) + [fifth]
    trailing += bowed(fifth, inner, 2.0) + [inner]
    outline = [(0, 0), (19, 0)] + trailing

    return outline, trailing, 20, [tip, fourth, fifth], False, True


def tail_membrane():
    # Перепонка между задними лапами: от таза назад на 10 вокселей, сужается, задний край провисает к тазу.
    voxels = {}

    for v in range(10):
        half_width = 4.0 - v * 0.2

        for x in range(8):
            offset = abs(x + 0.5 - 4.0)
            deepest = 9.0 - (1.0 - offset / 4.0) * 3.0

            if offset > half_width or v > deepest:
                continue

            is_near_rear = v >= deepest - 1.5
            voxels[(x, 9 - v, 0)] = "membrane_edge" if is_near_rear else "membrane"

    # Крепление — голова кости Hips, передний край по середине.
    return voxels, (4.0, 0.5, 10.0)


# ---------------------------------------------------------------- .meta


def write_meta(name, pivot_unity):
    path = os.path.join(OUTPUT_DIR, name + ".vox.meta")

    if os.path.isfile(path) is False:
        print("  нет .meta у %s — Unity создаст его при импорте, запусти скрипт ещё раз" % name)
        return

    with open(path, encoding="utf-8") as file:
        text = file.read()

    x, y, z = pivot_unity
    text = re.sub(r"_detail: \d+", "_detail: %d" % DETAIL_DOUBLE, text)
    text = re.sub(r"_pivot: \d+", "_pivot: 2", text)
    text = re.sub(r"_customPivotVoxels: \{[^}]*\}", "_customPivotVoxels: {x: %s, y: %s, z: %s}" % (fmt(x), fmt(y), fmt(z)), text)

    with open(path, "w", encoding="utf-8", newline="") as file:
        file.write(text)


def fmt(value):
    return ("%g" % value)


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    parts = {
        "WingedTorso": torso(),
        "WingedHead": head(),
        "WingedFoot": foot(),
        "WingedLeg": leg_rod(),
        "WingedTailMembrane": tail_membrane(),
    }

    # Высота кости внутри пластины по слоям файла: перепонка — слой 1, то есть [1, 2).
    # Плечо — кость по середине перепонки, предплечье — перепонка на полвокселя выше, кисть — на четверть ниже.
    wing_bone_heights = {"Upper": 1.5, "Lower": 1.0, "Hand": 1.75}

    for name, builder in (("Upper", upper_wing), ("Lower", lower_wing), ("Hand", hand_wing)):
        outline, trailing, length, fingers, has_arm, has_thumb = builder()
        cells, front = membrane(outline, trailing, length, fingers, has_arm, has_thumb)
        bone_height = wing_bone_heights[name]
        edge = front + 1

        parts["WingedWing" + name + "Right"] = (cells, (0.0, bone_height, edge))
        parts["WingedWing" + name + "Left"] = (mirrored(cells, length), (float(length), bone_height, edge))

    for name, (voxels, pivot) in parts.items():
        size = write_vox(os.path.join(OUTPUT_DIR, name + ".vox"), voxels)
        write_meta(name, pivot)

        print("PART %s size=%s voxels=%d pivot=%s" % (name, size, len(voxels), pivot))

    # Прежние имена файлов кисти остались в ассетах вида: старая пластина кисти называлась Tip.
    for side in ("Left", "Right"):
        old = os.path.join(OUTPUT_DIR, "WingedWingTip" + side + ".vox")

        if os.path.isfile(old):
            print("  устаревшая часть %s — удалить вместе с .meta" % old)


main()

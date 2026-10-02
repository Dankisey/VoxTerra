# Генерирует части волколака — крупного волка-моба — в формате .vox, в стиле Cube World и Trove.
#
# Запуск из корня репозитория:  python Tools/Vox/build_werewolf_parts.py
#
# Воксель — 1/16 блока = 0.0625 м, как у болванки четвероногого. Цвета запечены в воксели,
# тонировка частей белая; глаза — отдельная часть, её тонировка ярче белого, и так они светятся.
#
# Части строятся в осях существа, а не в осях файла: x вправо, y вверх от ступней, z вперёд
# от корня (середина между поясами ног). Клетка (x, y, z) занимает [x, x+1) * 0.0625 м по каждой
# оси. Числа костей — те же, что в Tools/Blender/build_werewolf_rig.py, и каждая часть висит
# на своей кости ровно в её начале: смещение части в виде нулевое, поворот тоже.
#
# Точку крепления каждой части скрипт пишет в WerewolfParts.json рядом с частями, а в импорт
# её переносит команда CubePG > Creatures > Build Werewolf Content. Руками точки не набираются:
# размер части и её точка крепления меняются только вместе (.claude/pitfalls/character-art.md).
#
# Что взято со стиля (как у игрока, гайд Trove): объём прорисован рукой — светлее верх, темнее
# низ и бока, без шума; насыщенный цвет только акцентами (глаза, пасть); нет вокселей, связанных
# только углом; нет цветов темнее 10,10,10. От волка: длинная морда, стоячие уши, глубокая грудь
# со светлой манишкой, мощный загривок гривой и поднятый пушистый хвост.
#
# Нижняя челюсть — отдельная часть на своей кости Jaw: пасть открывается поворотом кости,
# голова без челюсти — это череп с верхней частью морды. Под верхними клыками в челюсти
# оставлены пазы, чтобы закрытая пасть не протыкала саму себя.

import json
import os
import struct

OUTPUT_DIR = "Assets/_Project/Art/Parts/Werewolf"
PIVOTS_FILE = "WerewolfParts.json"

# Начала костей в клетках существа: (x, y, z). Совпадают с build_werewolf_rig.py.
SPINE = (0, 10, 0)
NECK = (0, 12, 10)
HEAD = (0, 15, 13)
JAW = (0, 13, 14)
TAIL = (0, 14, -12)
ANKLE = (0, 0, 0)        # стопа строится сразу от своей кости

PALETTE = {
    "fur_deep": (24, 21, 25),
    "fur_shadow": (34, 30, 34),
    "fur_dark": (48, 43, 46),
    "fur_mid": (68, 61, 62),
    "fur_light": (96, 88, 86),
    "grizzle": (128, 122, 120),
    "chest": (104, 97, 94),
    "chest_shadow": (78, 72, 71),
    "nose": (16, 14, 16),
    "mouth": (92, 30, 34),
    "tongue": (156, 62, 70),
    "tooth": (232, 226, 210),
    "claw": (206, 198, 182),
    "ear_inner": (92, 58, 60),
    "eye": (255, 176, 36),
    "eye_hot": (255, 232, 140),
}
COLOR_INDEX = {name: index + 1 for index, name in enumerate(PALETTE)}


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def write_part(name, cells, bone):
    """cells: (x, y, z) клетки существа -> имя цвета. Возвращает точку крепления в осях Unity, в вокселях модели."""
    min_x = min(x for x, _, _ in cells)
    min_y = min(y for _, y, _ in cells)
    min_z = min(z for _, _, z in cells)

    # Ось файла: X вправо, Y вглубь (в Unity это Z, вперёд), Z вверх.
    voxels = {(x - min_x, z - min_z, y - min_y): color for (x, y, z), color in cells.items()}
    size = tuple(max(point[axis] for point in voxels) + 1 for axis in range(3))
    records = b"".join(bytes((x, y, z, COLOR_INDEX[color])) for (x, y, z), color in sorted(voxels.items()))

    palette = [(255, 255, 255, 255)] * 256

    for color_name, index in COLOR_INDEX.items():
        palette[index - 1] = PALETTE[color_name] + (255,)

    body = chunk(b"SIZE", struct.pack("<iii", *size))
    body += chunk(b"XYZI", struct.pack("<i", len(voxels)) + records)
    body += chunk(b"RGBA", b"".join(bytes(color) for color in palette))

    with open(os.path.join(OUTPUT_DIR, name + ".vox"), "wb") as file:
        file.write(b"VOX " + struct.pack("<i", 150) + chunk(b"MAIN", b"", body))

    bone_x, bone_y, bone_z = bone
    pivot = (bone_x - min_x, bone_y - min_y, bone_z - min_z)

    print("PART %s size=%s voxels=%d pivot=%s" % (name, size, len(voxels), pivot))

    return pivot


def mirrored_x(x):
    """Клетка, симметричная клетке x относительно средней линии: тело занимает [-w, w)."""
    return -1 - x


# ---------------------------------------------------------------- торс


def torso_profile(z):
    """(полуширина, низ включительно, верх исключительно) поперечного сечения торса на клетке z."""
    half_width = 3 if z == -11 else (5 if z >= 2 else 4)

    # Низ торса не опускается ниже 0.5 м — как у четвероногого, на ногах которого волколак стоит.
    # Ниже торс заходил в ступеньку, пока передний пояс поднимался (QuadrupedAssetTests).
    # Глубину груди даёт горб холки сверху, а не брюхо снизу.
    if z == -11:
        bottom = 9
    elif z <= -7:
        bottom = 8
    elif z <= 0:
        bottom = 9           # подтянутый живот
    else:
        bottom = 8

    tops = {-11: 14, -10: 15, 2: 17, 3: 18, 10: 18}
    top = tops.get(z, 19 if 4 <= z <= 9 else 16)

    return half_width, bottom, top


def torso():
    # Торс от крупа (z = -11) до груди (z = 10): 22 клетки = 1.375 м, ровно как у четвероногого.
    # Холка горбом до 1.19 м, над ней грива — отдельная часть на шее. Пояса ног стоят на z = -8 и z = +8.
    cells = {}

    for z in range(-11, 11):
        half_width, bottom, top = torso_profile(z)

        for x in range(-half_width, half_width):
            for y in range(bottom, top):
                is_side = x in (-half_width, half_width - 1)
                is_edge = is_side and y in (bottom, top - 1)
                is_end = z in (-11, 10) and is_side and y >= top - 2

                if is_edge or is_end:
                    continue

                cells[(x, y, z)] = torso_color(x, y, z, half_width, bottom, top, is_side)

    # Лохмы манишки нарисованы на низе груди, а не свисают под ним: свисающие опускали торс.
    for z in (5, 7, 9):
        for x in (-3, -1, 0, 2):
            cells[(x, 8, z)] = "chest"

    # Корень хвоста — бугор на крупе: хвост поднят, и без бугра между ним и спиной была бы щель.
    for z in (-11, -10):
        top = torso_profile(z)[2]

        for x in (-1, 0):
            for y in range(top, TAIL_BOTTOM + 1):
                cells[(x, y, z)] = "fur_mid"

    # Седой хребет на холке: короткие пряди над горбом, выше к гриве.
    for z, height in ((4, 1), (6, 1), (8, 1)):
        for x in (-1, 0):
            for step in range(height):
                cells[(x, 19 + step, z)] = "grizzle"

    return cells


def torso_color(x, y, z, half_width, bottom, top, is_side):
    is_top = y == top - 1
    is_chest_front = z >= 8 and y <= 12 and is_side is False

    if y == bottom:
        return "fur_deep"

    if is_chest_front:
        return "chest"

    if is_top:
        is_ridge = x in (-1, 0)
        is_withers = z >= 3

        if is_ridge and is_withers:
            return "fur_light"

        # Тёмное «седло» на спине, как у волка.
        return "fur_shadow" if -8 <= z <= 1 and x in (-2, -1, 0, 1) else "fur_mid"

    if y <= bottom + 1:
        return "fur_shadow"

    if is_side and y >= top - 3:
        return "fur_mid"

    return "fur_dark"


# ---------------------------------------------------------------- шея и грива


NECK_RANGES = {8: (10, 19), 9: (10, 20), 10: (10, 20), 11: (11, 20), 12: (12, 20), 13: (13, 19), 14: (14, 18)}


def neck():
    # Шея толщиной в торс, сверху и с боков грива: загривок выше холки и шире шеи.
    # Шея начинается внутри торса, иначе на наклоне укуса между ними откроется щель.
    cells = {}

    for z, (bottom, top) in NECK_RANGES.items():
        for x in range(-4, 4):
            for y in range(bottom, top):
                is_side = x in (-4, 3)
                is_edge = is_side and y in (bottom, top - 1)

                if is_edge:
                    continue

                cells[(x, y, z)] = neck_color(x, y, z, bottom, top, is_side)

    # Боковые пряди гривы: столбики разной длины, светлее на кончиках.
    locks = {9: 14, 10: 15, 11: 14, 12: 16}

    for z, lowest in locks.items():
        top = NECK_RANGES[z][1] - 1

        for x in (-5, 4):
            for y in range(lowest, top):
                cells[(x, y, z)] = "fur_mid" if y == lowest else "fur_dark"

    # Гребень гривы — пряди над шеей, седые на кончиках.
    for z, height in ((9, 2), (10, 1), (11, 2), (12, 1)):
        top = NECK_RANGES[z][1]

        for x in (-1, 0):
            for step in range(height):
                cells[(x, top + step, z)] = "grizzle" if step == height - 1 else "fur_light"

    for z in (10, 12):
        top = NECK_RANGES[z][1]

        for x in (-3, 2):
            cells[(x, top, z)] = "fur_light"

    return cells


def neck_color(x, y, z, bottom, top, is_side):
    if y >= top - 1:
        return "fur_mid"

    is_throat = z >= 11 and y <= bottom + 1 and is_side is False

    if is_throat:
        return "chest"

    if y == bottom:
        return "fur_shadow"

    return "fur_dark"


# ---------------------------------------------------------------- голова


# Глаза на углах лба: видны и спереди, и сбоку. Внутренняя клетка горячее — свечение к центру.
EYE_CELLS = {(-4, 15, 16): "eye", (-3, 15, 16): "eye_hot", (2, 15, 16): "eye_hot", (3, 15, 16): "eye"}
FANG_CELLS = {(-2, 12, 19), (1, 12, 19)}


def head():
    # Череп 8 x 5 x 5 (0.5 x 0.31 x 0.31 м) и верхняя часть морды 4 x 2 x 5 вперёд — до 1.375 м
    # от корня. Нижней челюсти здесь нет: она своя часть на кости Jaw.
    cells = {}

    for z in range(12, 17):
        for x in range(-4, 4):
            for y in range(13, 18):
                is_side = x in (-4, 3)
                is_top = y == 17
                is_back = z == 12
                is_bevel = (is_side and (is_top or y == 13)) or (is_back and is_top)

                if is_bevel or (x, y, z) in EYE_CELLS:
                    continue

                if is_top:
                    color = "fur_mid"
                elif y == 13:
                    color = "fur_shadow"
                else:
                    color = "fur_dark"

                cells[(x, y, z)] = color

    # Нависшие брови над глазами — тень делает взгляд злым.
    for x in (-4, -3, 2, 3):
        cells[(x, 16, 17)] = "fur_deep"

    add_muzzle(cells)
    add_ears(cells)
    add_cheek_ruff(cells)

    for cell in FANG_CELLS:
        cells[cell] = "tooth"

    return cells


def add_muzzle(cells):
    for z in range(17, 22):
        for x in range(-2, 2):
            for y in (13, 14):
                is_side = x in (-2, 1)
                is_tip_corner = z == 21 and is_side and y == 14

                if is_tip_corner:
                    continue

                if y == 13 and z == 21:
                    color = "fur_shadow"
                elif y == 13:
                    # Нёбо и верхний ряд зубов видны, только когда пасть открыта.
                    color = "tooth" if is_side else "mouth"
                elif is_side:
                    color = "chest_shadow"
                else:
                    color = "fur_mid"

                cells[(x, y, z)] = color

    # Нос — тёмная мочка на кончике морды, переносица чуть светлее.
    for x in (-1, 0):
        cells[(x, 14, 21)] = "nose"
        cells[(x, 14, 17)] = "fur_light"


def add_ears(cells):
    # Стоячее ухо: 2 x 2 у основания, сужается к острому кончику, изнанка смотрит вперёд.
    left_ear = {
        (-4, 18, 12): "fur_dark", (-3, 18, 12): "fur_dark",
        (-4, 18, 13): "fur_dark", (-3, 18, 13): "ear_inner",
        (-4, 19, 12): "fur_dark", (-3, 19, 12): "fur_mid",
        (-4, 19, 13): "ear_inner",
        (-4, 20, 12): "fur_mid",
        (-4, 21, 12): "fur_light",
    }

    for (x, y, z), color in left_ear.items():
        cells[(x, y, z)] = color
        cells[(mirrored_x(x), y, z)] = color


def add_cheek_ruff(cells):
    # Брыли: шерсть по бокам черепа уходит назад и вниз прядями.
    for z, lowest in ((12, 12), (13, 13), (14, 14)):
        for y in range(lowest, 17):
            color = "fur_mid" if y == lowest else "fur_dark"
            cells[(-5, y, z)] = color
            cells[(4, y, z)] = color

    for z in (12, 13):
        for x in (-4, -3, 2, 3):
            cells[(x, 12, z)] = "fur_shadow"


def eyes():
    return dict(EYE_CELLS)


# ---------------------------------------------------------------- нижняя челюсть


def jaw():
    # 4 x 2 x 7 от шарнира вперёд, на клетку короче верхней морды. Верх — язык и нижний ряд зубов,
    # пазы под верхними клыками; снизу борода светлой шерсти.
    cells = {}

    for z in range(14, 21):
        for x in range(-2, 2):
            is_side = x in (-2, 1)

            if (x, 12, z) not in FANG_CELLS:
                if is_side:
                    color = "tooth"
                elif z == 20:
                    color = "fur_shadow"     # губа спереди: язык из закрытой пасти не торчит
                elif z <= 18:
                    color = "tongue"
                else:
                    color = "mouth"

                cells[(x, 12, z)] = color

            is_chin_corner = z == 20 and is_side

            if is_chin_corner is False:
                cells[(x, 11, z)] = "chest_shadow" if is_side else "fur_shadow"

    for z in (14, 15, 16):
        for x in range(-2, 2):
            cells[(x, 10, z)] = "chest" if z < 16 else "chest_shadow"

    return cells


# ---------------------------------------------------------------- хвост


# Низ хвоста, клетки: 1.125 м, на полметра выше таза. Хвост в коробке своей части целиком
# выше этого уровня, и ниже его быть не может — см. tail().
TAIL_BOTTOM = 18

# Срез хвоста по z: (полуширина, низ, верх исключительно). Хвост поднят и загибается кверху.
TAIL_SLICES = {
    -12: (1, 18, 20),
    -13: (2, 18, 21),
    -14: (2, 19, 22),
    -15: (2, 19, 22),
    -16: (1, 20, 22),
    -17: (1, 21, 22),
}


def tail():
    # Поднятый пушистый хвост — злой волк несёт его высоко. Висячий хвост тело проверку ступенькой
    # не проходит: на подъёме корпус задирает нос на 45° вокруг заднего пояса, и всё позади таза
    # уходит вниз, а на спуске задний пояс садится, когда хвост ещё над ступенькой. Чтобы пройти
    # оба случая, коробка хвоста лежит целиком на полметра выше таза: на спуске она над краем
    # ступени с запасом 12 см, на подъёме — 0.45 м до земли при наклоне 55°. Конец — не дальше
    # 0.5625 м за задним поясом. Тест меряет коробку части, а не воксели: хвост, свисающий ниже
    # хоть одной клеткой, опускает её всю.
    cells = {}

    for z, (half, low, high) in TAIL_SLICES.items():
        for x in range(-half, half):
            for y in range(low, high):
                is_corner = half == 2 and x in (-2, 1) and y in (low, high - 1)

                if is_corner:
                    continue

                if z <= -16:
                    color = "grizzle"
                elif y == high - 1:
                    color = "fur_mid"
                elif y == low:
                    color = "fur_shadow"
                else:
                    color = "fur_dark"

                cells[(x, y, z)] = color

    return cells


# ---------------------------------------------------------------- стопа


def foot():
    # Лапа 4 x 2 x 4 под щиколоткой, пальцы клеткой впереди и светлые когти. Одна лапа на все четыре ноги.
    cells = {}

    for x in range(-2, 2):
        for z in range(-2, 2):
            cells[(x, -1, z)] = "fur_dark"
            cells[(x, -2, z)] = "fur_shadow"

        cells[(x, -2, 2)] = "fur_dark"
        cells[(x, -2, 3)] = "claw"

    return cells


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    parts = [
        ("WerewolfTorso", torso(), SPINE),
        ("WerewolfNeck", neck(), NECK),
        ("WerewolfHead", head(), HEAD),
        ("WerewolfEyes", eyes(), HEAD),
        ("WerewolfJaw", jaw(), JAW),
        ("WerewolfTail", tail(), TAIL),
        ("WerewolfFoot", foot(), ANKLE),
    ]

    entries = []

    for name, cells, bone in parts:
        pivot = write_part(name, cells, bone)
        entries.append({"_name": name, "_pivot": {"x": pivot[0], "y": pivot[1], "z": pivot[2]}})

    with open(os.path.join(OUTPUT_DIR, PIVOTS_FILE), "w", encoding="utf-8", newline="\n") as file:
        json.dump({"_parts": entries}, file, indent=2)
        file.write("\n")

    print("PIVOTS", os.path.join(OUTPUT_DIR, PIVOTS_FILE))


main()

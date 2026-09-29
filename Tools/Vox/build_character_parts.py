# Генерирует части персонажа игрока в формате .vox — в стиле Cube World и Trove.
#
# Запуск из корня репозитория:  python Tools/Vox/build_character_parts.py
#
# Что взято со стиля (разбор — .claude/docs/locomotion-debug-log.md, «Персонаж в стиле Cube World и Trove»):
# - крупная голова-блок, туловище одним блоком, кисти и ступни висят отдельно — ног и рук нет;
# - лицо и волосы — отдельные слои поверх головы, как в редакторах Cube World и Trove;
# - объём прорисован рукой: чуть темнее низ и бока, светлее верх; никакого шума и автоградиентов,
#   без вокселей, соединённых только углом, и без цветов темнее 10,10,10 (гайд Trove).
#
# Основные части перекрашиваются цветом своего слота: цвет вершины умножается на тонировку.
# Поэтому голова, туловище, кисти и ступни нарисованы оттенками серого — белый даёт ровно цвет
# слота, серый его тень, — и редактор внешности по-прежнему красит их целиком. Лицо и волосы —
# навесные части, их тонировка белая, и цвета у них свои.
#
# Габариты туловища, кистей и ступней прежние: на них настроены позы, хват оружия и правило
# «кисть не внутри торса». Голова сменила форму: череп 10 x 10 x 11 плюс уши по бокам — те же
# 12 вокселей ширины, упор в ширину коробки столкновений (CharacterCatalogLimits). Волосы не
# физичны и за этот предел выходят — навесных частей он не касается.
#
# Точки крепления и детализацию скрипт вписывает в .meta сам.

import os
import re
import struct

OUTPUT_DIR = "Assets/_Project/Art/Parts"

# Режимы точки крепления импортёра: 0 — низ по центру, 2 — своя точка.
PIVOT_BOTTOM_CENTER = 0
PIVOT_CUSTOM = 2
DETAIL_BASE = 1
DETAIL_DOUBLE = 2


def gray(value):
    return (value, value, value)


# Оттенки перекрашиваемых частей: доля яркости цвета слота.
LIGHT = gray(255)
SIDE = gray(228)
SHADE = gray(205)
DEEP = gray(170)
HEM = gray(150)
BELT = gray(72)
BUCKLE = gray(235)
SOLE = gray(110)
BLUSH = (255, 200, 196)

# Цвета навесных частей.
EYE_WHITE = (245, 243, 238)
IRIS = (58, 40, 30)
LID = (34, 24, 22)
BROW = (74, 46, 28)
MOUTH = (132, 62, 58)
HAIR_TOP = (142, 89, 49)
HAIR = (126, 78, 43)
HAIR_DARK = (104, 63, 34)


def chunk(chunk_id, content, children=b""):
    return chunk_id + struct.pack("<ii", len(content), len(children)) + content + children


def write_vox(path, voxels, size=None):
    """voxels: словарь (x, y, z) -> цвет RGB в осях файла. Палитра собирается из самих цветов."""
    colors = sorted(set(voxels.values()))
    index_of = {color: index + 1 for index, color in enumerate(colors)}

    if size is None:
        size = tuple(max(point[axis] for point in voxels) + 1 for axis in range(3))

    records = b"".join(bytes((x, y, z, index_of[color])) for (x, y, z), color in sorted(voxels.items()))
    palette = [(255, 255, 255, 255)] * 256

    for color, index in index_of.items():
        palette[index - 1] = color + (255,)

    body = chunk(b"SIZE", struct.pack("<iii", *size))
    body += chunk(b"XYZI", struct.pack("<i", len(voxels)) + records)
    body += chunk(b"RGBA", b"".join(bytes(color) for color in palette))

    with open(path, "wb") as file:
        file.write(b"VOX " + struct.pack("<i", 150) + chunk(b"MAIN", b"", body))

    return size


# ---------------------------------------------------------------- голова

SKULL_X = range(1, 11)      # 10 вширь, уши на x = 0 и 11
SKULL_Y = range(0, 10)      # 10 вглубь, лицо на y = 9, нос выступает на y = 10
SKULL_Z = range(0, 11)      # 11 ввысь от шеи
HEAD_DEPTH = 11             # с носом


def is_skull(x, y, z):
    """Клетка черепа: коробка 10 x 10 x 11 со срезанными рёбрами и челюстью уже лба."""
    is_inside = x in SKULL_X and y in SKULL_Y and z in SKULL_Z

    if is_inside is False:
        return False

    top = SKULL_Z[-1]
    is_side = x in (SKULL_X[0], SKULL_X[-1])
    is_back = y == SKULL_Y[0]
    is_front = y == SKULL_Y[-1]

    # Вертикальные рёбра срезаны: сверху голова читается восьмигранником, а не квадратом.
    if is_side and (is_back or is_front):
        return False

    # Край макушки опущен на воксель — верх скруглён, но лоб остаётся ровным под лицо.
    if z == top and (is_side or is_back or is_front):
        return False

    # Челюсть уже черепа, затылок у шеи подрезан.
    if z <= 1 and is_side:
        return False

    if z == 0 and is_back:
        return False

    return True


def head():
    voxels = {}

    for x in SKULL_X:
        for y in SKULL_Y:
            for z in SKULL_Z:
                if is_skull(x, y, z) is False:
                    continue

                is_bevel = x in (2, 9) and y in (SKULL_Y[0], SKULL_Y[-1])
                is_side = x in (SKULL_X[0], SKULL_X[-1]) or y == SKULL_Y[0] or is_bevel

                if z <= 1:
                    shade = SHADE
                elif is_side:
                    shade = SIDE
                else:
                    shade = LIGHT

                voxels[(x, y, z)] = shade

    # Румянец под глазами: чуть розовее цвета кожи, на любом её оттенке.
    for x in (2, 9):
        voxels[(x, 9, 3)] = BLUSH

    # Нос 2 x 1 x 2 по центру лица, низ в тени.
    for x in (5, 6):
        voxels[(x, 10, 4)] = LIGHT
        voxels[(x, 10, 3)] = SIDE

    # Уши: 1 вширь, 2 вглубь, 3 ввысь, внутренняя сторона в тени.
    for ear_x in (0, 11):
        for y in (4, 5):
            for z in (3, 4, 5):
                voxels[(ear_x, y, z)] = SHADE if y == 5 and z == 4 else SIDE

    return voxels, None


def face():
    # Лицо в полвокселя головы (детализация Double): тонкий слой на передней грани черепа.
    # Сетка по x — ширина черепа, 20 мелких вокселей; по z — высота от шеи.
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    # Глаза как в Cube World: тёмная радужка 2 x 3 и веко с ресницей наружу. Блик у обоих глаз
    # с одной стороны — свет один; белок по краю косил глаза к носу.
    for left_x, right_x in ((4, 15), (5, 14)):
        for z in (9, 10, 11):
            put(left_x, z, IRIS)
            put(right_x, z, IRIS)

    for left_x, right_x in ((3, 16), (4, 15), (5, 14)):
        put(left_x, 12, LID)
        put(right_x, 12, LID)

    put(4, 11, EYE_WHITE)
    put(14, 11, EYE_WHITE)

    for x in range(3, 7):
        put(x, 14, BROW)
        put(19 - x, 14, BROW)

    for x in range(8, 12):
        put(x, 3, MOUTH)

    # Сетка задана шириной черепа, а не габаритом рисунка: крепление — середина низа задней грани.
    return voxels, (20, 1, 22), (10.0, 0.0, 0.0)


def is_above_hairline(x, y, z):
    """Где волосам можно расти: над лбом, над ушами по бокам и низко на затылке."""
    is_front = y >= SKULL_Y[-1]
    is_face_side_lock = x <= SKULL_X[0] or x >= SKULL_X[-1]

    if is_front:
        return z >= (5 if is_face_side_lock else 9)

    if y <= 1:
        return z >= (3 if x % 3 == 1 else 2)

    return z >= 6


def hair_thickness(x, y, z):
    """Насколько далеко от черепа тянутся волосы: у шеи облегают, к макушке пышнее, на темени шапкой."""
    # Толщина растёт плавно: скачок с одного вокселя на два на одной высоте давал карниз,
    # и волосы сидели шляпкой жёлудя.
    if z >= SKULL_Z[-1]:
        crown = 1.0 - ((x - 5.5) / 6.5) ** 2 - ((y - 4.0) / 6.5) ** 2
        return 1.7 + 1.3 * max(crown, 0.0)

    return 1.0 + 0.2 * max(z - 6, 0)


def hair():
    # Волосы не физичны и выходят за силуэт головы (решение пользователя от 2026-09-29), поэтому
    # строятся от формы черепа: всё, что ближе к нему, чем толщина волос в этом месте, и выше
    # линии роста. Сверху — шапка с куполом и вихрами, иначе макушка выглядела сплюснутой.
    skull = [(x, y, z) for x in SKULL_X for y in SKULL_Y for z in SKULL_Z if is_skull(x, y, z)]
    head_cells, _ = head()
    voxels = {}

    for x in range(-3, 15):
        for y in range(-3, 12):
            for z in range(0, 17):
                if (x, y, z) in head_cells or is_above_hairline(x, y, z) is False:
                    continue

                reach = hair_thickness(x, y, z)
                is_near_skull = any(
                    (x - sx) ** 2 + (y - sy) ** 2 + (z - sz) ** 2 <= reach * reach
                    for sx, sy, sz in skull
                )

                if is_near_skull:
                    voxels[(x, y, z)] = HAIR

    # Чёлка до бровей прядями разной длины: брови на уровне z = 7, лицо ниже не закрывается.
    for x, bottom in zip(range(2, 10), (9, 8, 9, 8, 8, 9, 8, 9)):
        for z in range(bottom, 11):
            voxels[(x, 10, z)] = HAIR

    # Вихры на макушке пологие и зачёсаны назад: прядь в два вокселя лежит, а не торчит ёжиком.
    for x, y in ((4, 7), (7, 5), (5, 2)):
        column_top = max(z for (cx, cy, z) in voxels if cx == x and cy == y)
        voxels[(x, y, column_top + 1)] = HAIR_TOP
        voxels[(x, y - 1, column_top + 1)] = HAIR_TOP

    # Три тона, в основном сплошной цвет (гайд Trove): светлая макушка, основной тон, и на тон
    # темнее — только нижний край, где под волосами кончается линия роста, кончики чёлки и пряди.
    # Раньше тёмным красился любой воксель, под которым пусто: каждая ступенька утолщения давала
    # тёмный ободок вокруг головы, а светлый верх ступеньки — зебру.
    shaded = {}

    for (x, y, z), color in voxels.items():
        is_hem = (x, y, z - 1) not in voxels and is_above_hairline(x, y, z - 1) is False
        is_fringe_tip = y == 10 and (x, y, z - 1) not in voxels
        is_strand = (x % 3 == 0 and y <= 1) or (y % 3 == 0 and (x <= 0 or x >= 11))

        if is_hem or is_fringe_tip or (is_strand and z <= 9):
            shade = HAIR_DARK
        elif color == HAIR_TOP or z >= 11:
            shade = HAIR_TOP
        else:
            shade = HAIR

        shaded[(x, y, z)] = shade

    # Сдвиг в неотрицательные координаты файла; точка крепления — та же, что у головы.
    shift = tuple(-min(cell[axis] for cell in shaded) for axis in range(3))
    shifted = {(x + shift[0], y + shift[1], z + shift[2]): color for (x, y, z), color in shaded.items()}
    head_pivot_in_file = (6.0, HEAD_DEPTH / 2.0, 0.0)
    pivot_unity = (head_pivot_in_file[0] + shift[0], head_pivot_in_file[2] + shift[2], head_pivot_in_file[1] + shift[1])

    return shifted, pivot_unity


# ---------------------------------------------------------------- туловище, кисти, ступни


def torso():
    # 9 вширь, 6 вглубь, 12 ввысь — прежний габарит. Высота 12, а не 14: торс крепится к тазу
    # и тянется до низа головы, и после подъёма таза в 2026-08-30 лишние слои залезали в голову.
    # Туника с поясом, подол темнее, вырез ворота.
    width, depth, height = 9, 6, 12
    voxels = {}
    belt = 4

    for x in range(width):
        for y in range(depth):
            for z in range(height):
                is_vertical_edge = x in (0, width - 1) and y in (0, depth - 1)

                if is_vertical_edge:
                    continue

                is_side = x in (0, width - 1) or y == 0

                if z == belt:
                    shade = BELT
                elif z == 0:
                    shade = HEM
                elif z < belt:
                    shade = DEEP if is_side else SHADE
                else:
                    shade = SIDE if is_side else LIGHT

                voxels[(x, y, z)] = shade

    front = depth - 1
    voxels[(4, front, belt)] = BUCKLE

    # Вырез ворота треугольником из тени — без диагоналей, ступеньками.
    for x in range(2, 7):
        voxels[(x, front, height - 1)] = DEEP

    for x in range(3, 6):
        voxels[(x, front, height - 2)] = SHADE

    return voxels, None


def hand():
    # Кулак 4 x 4 x 4: низ и ладонь в тени, над пальцами — линия сгиба.
    voxels = {}

    for x in range(4):
        for y in range(4):
            for z in range(4):
                if z == 0:
                    shade = SHADE
                elif y == 3 and z == 1:
                    shade = SIDE
                else:
                    shade = LIGHT

                voxels[(x, y, z)] = shade

    return voxels, None


def foot():
    # Ботинок 4 x 6 x 2: тёмная подошва, светлый носок, пятка в тени.
    voxels = {}

    for x in range(4):
        for y in range(6):
            voxels[(x, y, 0)] = SOLE
            voxels[(x, y, 1)] = SIDE if y == 0 else LIGHT

    return voxels, None


# ---------------------------------------------------------------- .meta


def write_meta(name, pivot_mode, detail, pivot_unity):
    path = os.path.join(OUTPUT_DIR, name + ".vox.meta")

    if os.path.isfile(path) is False:
        print("  no .meta for %s yet: let Unity import it and run the script again" % name)
        return

    with open(path, encoding="utf-8") as file:
        text = file.read()

    if "_detail:" in text:
        text = re.sub(r"_detail: \d+", "_detail: %d" % detail, text)
    else:
        # У старых .meta поля детализации нет вовсе — импортёр тогда берёт базовую.
        text = text.replace("  _pivot:", "  _detail: %d\n  _pivot:" % detail, 1)

    text = re.sub(r"_pivot: \d+", "_pivot: %d" % pivot_mode, text)

    if pivot_unity is not None:
        x, y, z = pivot_unity
        text = re.sub(r"_customPivotVoxels: \{[^}]*\}", "_customPivotVoxels: {x: %g, y: %g, z: %g}" % (x, y, z), text)

    with open(path, "w", encoding="utf-8", newline="") as file:
        file.write(text)


def main():
    head_voxels, _ = head()
    hair_voxels, hair_pivot = hair()
    face_voxels, face_size, face_pivot = face()
    torso_voxels, _ = torso()
    hand_voxels, _ = hand()
    foot_voxels, _ = foot()

    # Крепление головы — низ по центру всего рисунка: 12 вширь и 11 вглубь с носом.
    # Волосы ложатся в ту же точку, её пересчитывает hair().
    head_pivot = (6.0, 0.0, HEAD_DEPTH / 2.0)

    parts = [
        ("Head", head_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, head_pivot),
        ("Hair", hair_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, hair_pivot),
        ("Face", face_voxels, face_size, PIVOT_CUSTOM, DETAIL_DOUBLE, face_pivot),
        ("Torso", torso_voxels, None, PIVOT_BOTTOM_CENTER, DETAIL_BASE, None),
        ("HandLeft", hand_voxels, None, 1, DETAIL_BASE, None),
        ("HandRight", hand_voxels, None, 1, DETAIL_BASE, None),
        ("FootLeft", foot_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, (2.0, 2.0, 2.0)),
        ("FootRight", foot_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, (2.0, 2.0, 2.0)),
    ]

    for name, voxels, size, pivot_mode, detail, pivot in parts:
        written = write_vox(os.path.join(OUTPUT_DIR, name + ".vox"), voxels, size)
        write_meta(name, pivot_mode, detail, pivot)

        print("PART %s size=%s voxels=%d" % (name, written, len(voxels)))


main()

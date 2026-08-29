# Собирает боевые клипы катаны на нашей собственной арматуре и выгоняет их в FBX.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_katana_clips.py
#
# Арматура берётся из build_character_rig.py, а не собирается заново: второй её копии
# в репозитории быть не должно — она разъедется с первой на первой же правке пропорций.
# Оттуда же приезжает и лечение осей, поэтому клип приходит в Unity стоя.
#
# ЧЕМ ЭТОТ СКРИПТ ОТЛИЧАЕТСЯ ОТ ПЕРВОЙ ВЕРСИИ
#
# Первая версия набирала позы углами костей, а судили по дуге клинка — и разошлось это
# сразу: кисть за весь удар уезжала по X на 0.14 м, то есть рез вообще не пересекал среднюю
# линию тела и читался как отмахивание. Углы руки, дающие нужную дугу, на бумаге не выводятся.
#
# Поэтому здесь наоборот: **дуга задаётся в мировых координатах**, а углы плеча, руки
# и предплечья под неё подбирает солвер. Автор пишет то, что и оценивает глазами — где
# в каком кадре кисть и куда смотрит кончик клинка. Корпус по-прежнему набирается углами:
# он читается как поза, а не как траектория.
#
# ОСИ МИРА, замерено прогоном позы покоя:
#   +Z вверх, персонаж смотрит в −Y, его правая рука в −X, левая в +X.
#   Значит рез «сверху справа вниз налево» ведёт кончик из (−X, высоко, +Y назад)
#   в (+X, низко, −Y вперёд).
#
# ОСИ КОСТЕЙ КОРПУСА, тоже замер:
#   позвоночник и таз:   X+ — наклон вперёд, X− — назад
#                        Z+ — наклон вправо (в сторону правой руки)
#                        Y+ — скрутка вправо, Y− — влево
#
# ЛЕВУЮ РУКУ КЛИПЫ НЕ АНИМИРУЮТ. Катана двуручная, но вторую кисть кладёт на рукоять код
# (CharacterRigDriver.PlaceOffHandOnGrip): кисти у персонажа — отдельные кубики без локтя,
# и держать их на рукояти ключами в каждом кадре каждого клипа значит однажды разъехаться
# и не заметить. Здесь же хват верен по построению, а клип отвечает только за меч и корпус.
#
# ДЛИТЕЛЬНОСТЬ. Клип обязан лечь в фазы боевого каталога кадр в кадр. Меняешь тайминг
# в CombatCatalog — меняй и здесь. Совпадение стережёт тест ActionClipsTests.
#
# РАДИУС КОНУСА ПОПАДАНИЯ берётся из строки REACH в выводе этого скрипта: это самый дальний
# вынос кончика клинка за активную фазу. Конус короче клинка означал бы меч, проходящий
# сквозь цель без урона.

import importlib.util
import math
import sys
import bpy
from mathutils import Vector

RIG_SCRIPT = "Tools/Blender/build_character_rig.py"
OUTPUT_DIR = "Assets/_Project/Art/Anims"

FRAME_RATE = 30

# Катана висит на правой кисти: пивот в точке хвата, кончик уходит от неё на 1.469 м.
# Направление клинка в осях персонажа — поворот на 20° по X от «вверх», ровно как задано
# в WeaponVisualCatalog. В осях Blender это (0, −sin20, cos20).
BLADE_LENGTH = 1.469
BLADE_DIRECTION = Vector((0.0, -math.sin(math.radians(20.0)), math.cos(math.radians(20.0))))

# ТЕЛО — ЗАПРЕТНАЯ ЗОНА ДЛЯ КИСТИ. Габариты сняты с моделей частей: торс 9x6 вокселей
# базовой кратности (0.5625 x 0.375 м) от таза до низа головы, голова 12x11 (0.75 x 0.6875 м)
# выше. Кисть — куб 0.25 м, поэтому её центр обязан стоять от коробки хотя бы на половину
# кубика. Без этой проверки цели набирались на глаз и заезжали внутрь: в замахе третьего
# удара кисть оказывалась на высоте 1.52 в 0.16 м впереди, то есть внутри головы.
#
# Оси здесь блендеровские: X вбок, Y вглубь (вперёд — минус), Z вверх.
BODY_BOXES = (
    (0.281, 0.188, 0.375, 1.25),
    (0.375, 0.344, 1.25, 2.0),
)
HAND_HALF = 0.125
BLADE_HALF = 0.02
# Вес запрета высокий: внутрь тела кисть не пускаем вовсе. Раньше он мешал попадать
# в цель, но мешала на самом деле не он, а несовместимость самих целей — см. ниже.
BODY_PENALTY = 40.0


# Насколько клинок зашёл в тело. Проверяется весь отрезок от кисти до кончика, а не одна
# точка: сквозь голову проходила именно середина клинка, а кисть при этом была снаружи.
def blade_penetration(hand, tip):
    worst = 0.0
    steps = 14

    for index in range(steps + 1):
        t = index / steps
        point = (
            hand[0] + (tip[0] - hand[0]) * t,
            hand[1] + (tip[1] - hand[1]) * t,
            hand[2] + (tip[2] - hand[2]) * t,
        )
        worst = max(worst, point_penetration(point, BLADE_HALF))

    return worst


# Насколько точка зашла в тело с заданным запасом. Ноль означает «снаружи».
def point_penetration(point, margin):
    worst = 0.0

    for half_x, half_y, z_min, z_max in BODY_BOXES:
        if point[2] < z_min - margin or point[2] > z_max + margin:
            continue

        out_x = abs(point[0]) - (half_x + margin)
        out_y = abs(point[1]) - (half_y + margin)

        if out_x >= 0.0 or out_y >= 0.0:
            continue

        worst = max(worst, min(-out_x, -out_y))

    return worst


# Насколько кисть зашла в тело. Ноль означает «снаружи».
def body_penetration(point):
    return point_penetration(point, HAND_HALF)


# Выталкивает цель кисти наружу по кратчайшему направлению. Возвращает точку и сдвиг.
def cleared_of_body(point):
    depth = body_penetration(point)

    if depth <= 0.0:
        return point, 0.0

    for half_x, half_y, z_min, z_max in BODY_BOXES:
        if point[2] < z_min - HAND_HALF or point[2] > z_max + HAND_HALF:
            continue

        out_x = abs(point[0]) - (half_x + HAND_HALF)
        out_y = abs(point[1]) - (half_y + HAND_HALF)

        if out_x >= 0.0 or out_y >= 0.0:
            continue

        if -out_x <= -out_y:
            sign = 1.0 if point[0] >= 0.0 else -1.0
            return (sign * (half_x + HAND_HALF), point[1], point[2]), -out_x

        sign = 1.0 if point[1] >= 0.0 else -1.0

        return (point[0], sign * (half_y + HAND_HALF), point[2]), -out_y

    return point, 0.0


# Приводит цель для кончика к длине клинка, сохраняя заданное направление.
#
# Нужно потому, что автор набирает две точки на глаз, и расстояние между ними почти никогда
# не равно 1.469 м. Несовместимую пару солвер удовлетворить не может в принципе и начинает
# делить ошибку между кистью и кончиком — кисть при этом уезжает куда попало, вплоть
# до попадания внутрь тела. Направление на кончик — это замысел автора, а длина — факт модели,
# поэтому сохраняем первое и восстанавливаем второе.
def tip_along_blade(hand, tip):
    direction = Vector(tip) - Vector(hand)
    length = direction.length

    if length < 1e-4:
        return tip

    direction = direction / length

    return tuple(Vector(hand) + direction * BLADE_LENGTH)


# Кисть — цель мягкая, кончик клинка — жёсткая. Рука короткая (0.5 м), и попасть кистью
# точно в заданную точку получается не всегда; дуга клинка при этом важнее, потому что
# именно её видно на экране и по ней же считается досягаемость.
HAND_WEIGHT = 0.5
TIP_WEIGHT = 1.0

# Пределы подбора. Плечу и руке позволено больше, чем позволил бы живой сустав: у персонажа
# нет ни плеча, ни локтя в кадре — только кисть-кубик, — и ограничивать нечего.
LIMITS = {
    "RightShoulder": ((-40.0, 40.0), (-40.0, 40.0), (-40.0, 40.0)),
    "RightUpperArm": ((-180.0, 180.0), (-180.0, 180.0), (-150.0, 150.0)),
    "RightLowerArm": ((-90.0, 120.0), (-120.0, 120.0), (-60.0, 60.0)),
}

SOLVED_BONES = ("RightShoulder", "RightUpperArm", "RightLowerArm")


# Первый удар: migi kesagiri, сверху справа вниз налево.
#
# Направление выбрано не вкусом. Ножны висят за спиной устьем к левому плечу, тянет правая
# рука, и клинок выходит вправо — из этой точки естественным продолжением идёт рез вниз-влево.
# Обратная диагональ потребовала бы проноса руки через всё тело до начала замаха.
def strike_one():
    return {
        "windup_end": 4,
        "active_end": 6,
        "last_frame": 12,
        "body": {
            0: {"Spine": (6, 0, 0), "Chest": (4, 0, 0)},
            2: {"Hips": (0, 10, 0), "Spine": (-4, 18, 0), "Chest": (-3, 12, 0),
                "UpperChest": (0, 8, 0), "Head": (0, -10, 0)},
            3: {"Hips": (0, 18, 0), "Spine": (-10, 34, 0), "Chest": (-6, 22, 0),
                "UpperChest": (0, 12, 0), "Head": (0, -20, 0)},
            4: {"Hips": (0, 10, 0), "Spine": (0, 20, 0), "Chest": (0, 13, 0),
                "UpperChest": (0, 7, 0), "Head": (1, -12, 0)},
            # Кадр 5 проходит через нейтраль: без него корпус разворачивается на 66°
            # за два тика и удар читается как рывок, а не как раскрутка.
            5: {"Hips": (0, -2, 0), "Spine": (10, -6, 0), "Chest": (6, -4, 0),
                "UpperChest": (2, -2, 0), "Head": (2, 2, 0)},
            6: {"Hips": (0, -20, 0), "Spine": (18, -30, 0), "Chest": (10, -20, 0),
                "UpperChest": (3, -11, 0), "Head": (4, 16, 0)},
            # Дальше тело <b>сразу начинает расслабляться</b>. В первой версии кадры 6 и 8
            # были почти одинаковыми, и персонаж четыре кадра стоял в конечной позе удара —
            # снаружи это и читалось как «дёрнулся и застыл».
            # Ключ на кадре 7 стоит не для рисунка, а по замеру: без него интерполяция
            # заводила клинок в тело на 0.18 м. Проверка между кадрами это и ловит.
            7: {"Hips": (0, -16, 0), "Spine": (16, -24, 0), "Chest": (9, -16, 0),
                "UpperChest": (2, -9, 0), "Head": (3, 13, 0)},
            8: {"Hips": (0, -12, 0), "Spine": (14, -18, 0), "Chest": (8, -12, 0),
                "UpperChest": (2, -7, 0), "Head": (3, 10, 0)},
            10: {"Hips": (0, -5, 0), "Spine": (9, -7, 0), "Chest": (5, -5, 0),
                 "UpperChest": (1, -3, 0), "Head": (1, 4, 0)},
            12: {"Spine": (6, 0, 0), "Chest": (4, 0, 0)},
        },
        "arc": {
            # Боевая стойка: меч перед собой чуть вправо, кончик вперёд и вверх.
            0: ((-0.18, -0.42, 0.80), (-0.30, -1.30, 1.55)),
            # Антиципация: меч пошёл вверх и назад, за правое плечо.
            2: ((-0.42, -0.14, 1.28), (-0.75, +0.50, 2.15)),
            # Пик замаха: клинок над правым плечом и позади. Из такой позы не передумаешь.
            # Он стоит на кадр раньше открытия окна попадания намеренно: иначе первый
            # активный тик приходится на позу, где меч ещё за спиной, и видимый центр удара
            # уезжает от конуса попадания.
            3: ((-0.40, +0.12, 1.44), (-1.00, +1.05, 2.05)),
            # Первый активный тик: клинок уже пошёл вниз и стоит справа от направления взгляда.
            4: ((-0.28, -0.22, 1.22), (-1.15, -0.55, 1.60)),
            # Середина активной фазы: клинок идёт через среднюю линию тела — и идёт
            # <b>вперёд</b>. Самая быстрая точка дуги здесь, на 60-70% пути, а не в конце.
            5: ((-0.12, -0.44, 1.10), (+0.28, -1.50, 1.25)),
            # Конец активной фазы: кончик ушёл вниз и влево, но остаётся впереди тела.
            # Первая версия уводила его на 78° вбок, и удар читался как «бьёт в левый бок».
            6: ((+0.02, -0.42, 0.88), (+0.80, -1.25, 0.60)),
            7: ((+0.05, -0.38, 0.85), (+1.10, -1.20, 0.42)),
            # Пронос: инерция доносит клинок вниз-влево, и только потом тело возвращается.
            8: ((+0.06, -0.34, 0.82), (+0.95, -0.90, 0.45)),
            # Промежуточный кадр возврата. Без него отход — один длинный отрезок, и клинок
            # висит в конечной позе, пока тело уже стоит.
            10: ((-0.05, -0.38, 0.92), (+0.50, -1.15, 1.05)),
            # Возврат в стойку. Совпадает с кадром 0, иначе на стыке с локомоцией рывок.
            12: ((-0.18, -0.42, 0.80), (-0.30, -1.30, 1.55)),
        },
    }


# Второй удар: hidari kesagiri, обратная диагональ снизу слева вверх направо.
#
# Начинается там, где кончился первый, — внизу слева. Отдельного подъёма меча ему не нужно:
# замах уже сделан проносом предыдущего удара, и тики замаха уходят на загрузку корпуса.
# Чередование диагоналей и есть то, что делает связку читаемой: три одинаковых взмаха
# подряд глаз не различает.
def strike_two():
    return {
        "windup_end": 5,
        "active_end": 7,
        "last_frame": 13,
        "body": {
            0: {"Hips": (0, -12, 0), "Spine": (14, -18, 0), "Chest": (8, -12, 0),
                "UpperChest": (2, -7, 0), "Head": (3, 10, 0)},
            2: {"Hips": (0, -20, 0), "Spine": (16, -26, 0), "Chest": (9, -18, 0),
                "UpperChest": (3, -10, 0), "Head": (4, 15, 0)},
            4: {"Hips": (0, -22, 0), "Spine": (10, -30, 0), "Chest": (6, -20, 0),
                "UpperChest": (2, -11, 0), "Head": (3, 17, 0)},
            5: {"Hips": (0, -14, 0), "Spine": (12, -20, 0), "Chest": (7, -13, 0),
                "UpperChest": (2, -8, 0), "Head": (2, 12, 0)},
            6: {"Hips": (0, 4, 0), "Spine": (4, 8, 0), "Chest": (2, 6, 0),
                "UpperChest": (0, 3, 0), "Head": (0, -4, 0)},
            7: {"Hips": (0, 22, 0), "Spine": (-8, 32, 0), "Chest": (-5, 22, 0),
                "UpperChest": (0, 12, 0), "Head": (-2, -20, 0)},
            8: {"Hips": (0, 19, 0), "Spine": (-8, 27, 0), "Chest": (-5, 19, 0),
                "UpperChest": (0, 10, 0), "Head": (-2, -17, 0)},
            9: {"Hips": (0, 15, 0), "Spine": (-7, 21, 0), "Chest": (-4, 14, 0),
                "UpperChest": (0, 8, 0), "Head": (-1, -13, 0)},
            10: {"Hips": (0, 11, 0), "Spine": (-4, 16, 0), "Chest": (-2, 11, 0),
                 "UpperChest": (0, 6, 0), "Head": (-1, -10, 0)},
            11: {"Hips": (0, 7, 0), "Spine": (0, 10, 0), "Chest": (0, 7, 0),
                 "UpperChest": (0, 4, 0), "Head": (0, -6, 0)},
            13: {"Spine": (6, 0, 0), "Chest": (4, 0, 0)},
        },
        "arc": {
            # Старт внизу слева — там, где кончился первый удар.
            0: ((+0.06, -0.34, 0.82), (+0.95, -0.90, 0.45)),
            # Замах — это <b>продолжение круга</b>, а не поза. Клинок доносит инерцию влево
            # и назад и оттуда идёт вверх. В первой версии он пять тиков стоял внизу слева,
            # и связка читалась как «воткнул лопату и подкинул содержимое».
            2: ((+0.10, -0.26, 0.74), (+1.35, +0.30, 0.40)),
            # Пик замаха — на кадр раньше окна попадания, по той же причине, что и у первого.
            4: ((+0.12, -0.14, 0.86), (+1.10, +0.55, 0.85)),
            # Первый активный тик: рез уже пошёл вверх и вперёд.
            5: ((+0.06, -0.36, 0.90), (+0.55, -1.30, 0.95)),
            # Активная фаза: рез идёт снизу вверх через среднюю линию и вперёд.
            6: ((-0.06, -0.44, 1.06), (-0.20, -1.50, 1.25)),
            # Конец активной фазы: клинок вверху справа, но всё ещё перед телом.
            7: ((-0.26, -0.40, 1.36), (-0.85, -1.15, 1.95)),
            # Ключ по замеру: без него клинок задевал голову на промежуточном кадре.
            8: ((-0.42, -0.30, 1.30), (-0.95, -0.95, 2.30)),
            # Пронос вверх-назад: инерция уносит клинок за правое плечо.
            9: ((-0.55, -0.26, 1.30), (-1.05, -0.75, 2.20)),
            10: ((-0.52, -0.30, 1.22), (-1.05, -1.00, 2.05)),
            11: ((-0.40, -0.36, 1.10), (-0.80, -1.20, 1.85)),
            13: ((-0.18, -0.42, 0.80), (-0.30, -1.30, 1.55)),
        },
    }


# Третий удар: вертикальный рез сверху вниз с максимальным вложением.
#
# Финишер связки: самый долгий замах и самый долгий отход. Диагоналей больше нет — после
# двух косых резов вертикаль читается как смена ритма, а не как третий такой же взмах.
def strike_three():
    return {
        "windup_end": 7,
        "active_end": 10,
        "last_frame": 17,
        "body": {
            0: {"Hips": (0, 8, 0), "Spine": (-6, 11, 0), "Chest": (-4, 7, 0),
                "UpperChest": (0, 4, 0), "Head": (-1, -7, 0)},
            4: {"Hips": (0, 2, 0), "Spine": (-7, 3, 0), "Chest": (-5, 2, 0),
                "UpperChest": (-2, 1, 0), "Head": (2, -2, 0)},
            6: {"Hips": (0, 0, 0), "Spine": (-10, 0, 0), "Chest": (-7, 0, 0),
                "UpperChest": (-3, 0, 0), "Head": (4, 0, 0)},
            7: {"Hips": (0, 0, 0), "Spine": (-2, 0, 0), "Chest": (-1, 0, 0),
                "UpperChest": (0, 0, 0), "Head": (1, 0, 0)},
            # Голова докручивается назад ровно на столько, на сколько корпус ушёл вперёд:
            # иначе складывающийся позвоночник тащит её за собой и удар читается как «лбом».
            8: {"Hips": (0, 0, 0), "Spine": (6, 0, 0), "Chest": (4, 0, 0),
                "UpperChest": (1, 0, 0), "Head": (-8, 0, 0)},
            9: {"Hips": (0, 0, 0), "Spine": (13, 0, 0), "Chest": (8, 0, 0),
                "UpperChest": (3, 0, 0), "Head": (-16, 0, 0)},
            10: {"Hips": (0, 0, 0), "Spine": (19, 0, 0), "Chest": (12, 0, 0),
                 "UpperChest": (4, 0, 0), "Head": (-24, 0, 0)},
            12: {"Hips": (0, 0, 0), "Spine": (14, 0, 0), "Chest": (9, 0, 0),
                 "UpperChest": (3, 0, 0), "Head": (-18, 0, 0)},
            14: {"Hips": (0, 0, 0), "Spine": (9, 0, 0), "Chest": (6, 0, 0),
                 "UpperChest": (2, 0, 0), "Head": (-11, 0, 0)},
            17: {"Spine": (6, 0, 0), "Chest": (4, 0, 0)},
        },
        # Замах у финишера идёт <b>вверх</b>, а не назад. В первой версии кончик уезжал
        # на 1.66 м за спину, кисти оказывались у самой головы, а корпус валился назад —
        # снаружи это читалось как удар лбом, а не как занесённый меч.
        "arc": {
            # Старт вверху справа — там, где кончился второй удар.
            0: ((-0.55, -0.26, 1.30), (-1.05, -0.75, 2.20)),
            # Меч идёт над головой, но кисти при этом уходят <b>вбок от головы</b>, а не
            # перед лицом. Это не вкус, а арифметика: рука длиной 0.5 м от плеча на высоте
            # 1.125 просто не достаёт до точки перед лицом, которая была бы вне головы —
            # голова занимает 0.34 м в глубину, а бюджет руки на этой высоте всего 0.38 м.
            4: ((-0.50, -0.12, 1.42), (-0.62, +0.45, 2.85)),
            # Пик замаха: клинок занесён и слегка завален назад. Дальше заваливать нельзя —
            # кончик уходит за спину и замах перестаёт читаться как замах. Стоит на кадр
            # раньше окна попадания — по той же причине, что у первых двух ударов.
            6: ((-0.50, +0.02, 1.46), (-0.58, +0.80, 2.80)),
            # Первый активный тик: клинок уже пошёл вниз и стоит почти вертикально.
            7: ((-0.42, -0.18, 1.52), (-0.35, -0.55, 2.85)),
            # Середина активной фазы: клинок падает по вертикали перед телом.
            # Ключ на кадре 8 поставлен по замеру: без него клинок проходил сквозь голову
            # на промежуточном кадре, хотя в обоих соседних ключах был снаружи.
            8: ((-0.30, -0.42, 1.30), (-0.28, -1.30, 2.30)),
            9: ((-0.12, -0.42, 1.20), (-0.20, -1.45, 1.20)),
            # Конец активной фазы: клинок внизу перед собой, корпус сложен.
            10: ((-0.10, -0.45, 0.90), (-0.15, -1.25, 0.45)),
            # Пронос: клинок продавливает вниз, тело догоняет. Ниже опускать нельзя —
            # кончик уходит под землю, и это видно.
            12: ((-0.08, -0.40, 0.80), (-0.12, -1.05, 0.50)),
            14: ((-0.12, -0.40, 0.92), (-0.20, -1.22, 0.95)),
            17: ((-0.18, -0.42, 0.80), (-0.30, -1.30, 1.55)),
        },
    }


CLIPS = {
    "KatanaStrike1": strike_one,
    "KatanaStrike2": strike_two,
    "KatanaStrike3": strike_three,
}


def load_rig_module():
    spec = importlib.util.spec_from_file_location("character_rig", RIG_SCRIPT)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)

    return module


def apply_body(rig, pose):
    for name, angles in pose.items():
        rig.pose.bones[name].rotation_euler = [math.radians(angle) for angle in angles]


def apply_arm(rig, params):
    for index, name in enumerate(SOLVED_BONES):
        angles = params[index * 3:index * 3 + 3]
        rig.pose.bones[name].rotation_euler = [math.radians(angle) for angle in angles]


def measure(rig, rest):
    bpy.context.view_layer.update()

    hand = rig.pose.bones["RightHand"]
    origin = rig.matrix_world @ hand.head
    delta = hand.matrix.to_3x3() @ rest.inverted()

    return origin, origin + (delta @ BLADE_DIRECTION) * BLADE_LENGTH


def cost(rig, rest, hand_target, tip_target):
    hand, tip = measure(rig, rest)
    inside = body_penetration((hand.x, hand.y, hand.z))
    blade = blade_penetration((hand.x, hand.y, hand.z), (tip.x, tip.y, tip.z))

    return (HAND_WEIGHT * (hand - hand_target).length_squared
            + TIP_WEIGHT * (tip - tip_target).length_squared
            + BODY_PENALTY * (inside * inside + blade * blade))


# Подбирает углы плеча, руки и предплечья так, чтобы кисть и кончик клинка встали в заданные
# точки. Покоординатный спуск с уменьшающимся шагом: девять параметров, гладкая функция,
# и всё считается за доли секунды — городить что-то умнее незачем.
#
# Старт всегда от решения предыдущего кадра. Это не оптимизация, а условие корректности:
# у одной и той же точки в пространстве есть несколько наборов углов, и без непрерывности
# рука между кадрами перекручивалась бы через плечо.
def solve_arm(rig, rest, start, hand_target, tip_target):
    best_params = None
    best_value = None

    for seed in seeds_from(start):
        params, value = descend(rig, rest, seed, hand_target, tip_target)

        # Непрерывность — тай-брейк, а не цель: из двух одинаково хороших решений берём
        # то, что ближе к прошлому кадру, иначе рука перекручивается между кадрами.
        drift = sum((params[i] - start[i]) ** 2 for i in range(len(params)))
        score = value + drift * 1e-6

        if best_value is None or score < best_value:
            best_value = score
            best_params = params

    apply_arm(rig, best_params)

    return best_params, cost(rig, rest, hand_target, tip_target)


# Несколько стартовых точек вместо одной. Одного старта от предыдущего кадра мало:
# покоординатный спуск застревает в ближайшей яме, и на резком переходе между позами
# рука уезжала за спину с невязкой 1.35 — то есть кончик промахивался мимо цели на метр.
def seeds_from(start):
    return [
        list(start),
        [0.0] * 9,
        [0.0, 0.0, 0.0, 60.0, 0.0, 30.0, 30.0, 0.0, 0.0],
        [0.0, 0.0, 0.0, -60.0, 0.0, -60.0, 40.0, 0.0, 0.0],
        [0.0, 0.0, 0.0, 90.0, 0.0, 60.0, 20.0, 0.0, 0.0],
        [0.0, 0.0, 0.0, -20.0, 90.0, -90.0, 60.0, 0.0, 0.0],
        [0.0, 0.0, 0.0, 120.0, -90.0, 20.0, 10.0, 0.0, 0.0],
    ]


def descend(rig, rest, seed, hand_target, tip_target):
    params = list(seed)
    bounds = []

    for name in SOLVED_BONES:
        bounds.extend(LIMITS[name])

    for index in range(len(params)):
        low, high = bounds[index]
        params[index] = min(max(params[index], low), high)

    apply_arm(rig, params)
    best = cost(rig, rest, hand_target, tip_target)

    for step in (48.0, 24.0, 12.0, 6.0, 3.0, 1.5, 0.75, 0.4, 0.2):
        improved = True

        while improved:
            improved = False

            for index in range(len(params)):
                low, high = bounds[index]

                for delta in (step, -step):
                    candidate = min(max(params[index] + delta, low), high)

                    if candidate == params[index]:
                        continue

                    previous = params[index]
                    params[index] = candidate
                    apply_arm(rig, params)
                    value = cost(rig, rest, hand_target, tip_target)

                    if value < best - 1e-9:
                        best = value
                        improved = True
                    else:
                        params[index] = previous

            apply_arm(rig, params)

    return params, best


def build_poses(rig, clip):
    rest = rig.pose.bones["RightHand"].bone.matrix_local.to_3x3()
    frames = sorted(clip["arc"])
    params = [0.0] * (len(SOLVED_BONES) * 3)
    solved = {}

    for frame in frames:
        for bone in rig.pose.bones:
            bone.rotation_euler = (0.0, 0.0, 0.0)

        body = clip["body"].get(frame, {})
        apply_body(rig, body)

        hand_target, tip_target = clip["arc"][frame]
        hand_target, pushed = cleared_of_body(hand_target)
        tip_target = tip_along_blade(hand_target, tip_target)

        if pushed > 0.0:
            print("CLEARED f%-2d кисть вытолкнута из тела на %.3f м" % (frame, pushed))

        params, residual = solve_arm(
            rig,
            rest,
            params,
            Vector(hand_target),
            Vector(tip_target))

        pose = dict(body)

        for index, name in enumerate(SOLVED_BONES):
            pose[name] = tuple(round(value, 2) for value in params[index * 3:index * 3 + 3])

        solved[frame] = pose

        hand, tip = measure(rig, rest)
        inside = body_penetration((hand.x, hand.y, hand.z))
        blade = blade_penetration((hand.x, hand.y, hand.z), (tip.x, tip.y, tip.z))
        print(
            "SOLVE f%-2d residual=%.4f hand=(%+.3f, %+.3f, %+.3f) tip=(%+.3f, %+.3f, %+.3f) inBody=%.3f blade=%.3f"
            % (frame, residual, hand.x, hand.y, hand.z, tip.x, tip.y, tip.z, inside, blade))

    return solved


def animate(rig, action_name, poses, last_frame):
    scene = bpy.context.scene
    scene.render.fps = FRAME_RATE
    scene.frame_start = 0
    scene.frame_end = last_frame

    action = bpy.data.actions.new(action_name)
    rig.animation_data_create()
    rig.animation_data.action = action

    # Таз обязан быть в списке всегда: без дорожки на корневой кости экспортёр выкидывает
    # её из бейка, а Unity ждёт корень в клипе — иначе ретаргет теряет опору.
    animated = sorted({name for pose in poses.values() for name in pose} | {"Hips"})
    hips = rig.pose.bones["Hips"]

    for frame in sorted(poses):
        scene.frame_set(frame)

        for name in animated:
            angles = poses[frame].get(name, (0, 0, 0))
            bone = rig.pose.bones[name]
            bone.rotation_euler = [math.radians(angle) for angle in angles]
            bone.keyframe_insert(data_path="rotation_euler", frame=frame)

        # Позиция таза кладётся здесь же, а не вторым проходом. Второй проход шёл без
        # frame_set, а keyframe_insert пишет <b>текущее</b> значение свойства — то есть
        # ставил во все кадры позу последнего. Скрутка корпуса из-за этого просто
        # не доезжала до экспорта, и удар терял вложение.
        hips.keyframe_insert(data_path="location", frame=frame)

    return animated


# Печатает, куда уехали кисть и кончик клинка в каждом ключевом кадре уже собранного клипа.
# Смотреть надо на две вещи: смену знака X у кончика — рез обязан пересечь среднюю линию
# тела, — и на строку REACH, по которой ставится радиус конуса попадания в CombatCatalog.
def report_arc(rig, name, poses, active_end, last_frame):
    scene = bpy.context.scene
    hand_bone = rig.pose.bones["RightHand"]
    rest = hand_bone.bone.matrix_local.to_3x3()
    reach = 0.0

    for frame in sorted(poses):
        scene.frame_set(frame)
        hand, tip = measure(rig, rest)
        radius = math.hypot(tip.x, tip.y)

        forward = -tip.y
        lateral = tip.x
        in_front = forward > 0.0 and abs(math.degrees(math.atan2(lateral, forward))) <= 60.0

        if frame <= active_end and in_front:
            reach = max(reach, radius)

        print(
            "ARC %s f%-2d hand=(%+.3f, %+.3f, %+.3f) tip=(%+.3f, %+.3f, %+.3f) tipRadius=%.3f"
            % (name, frame, hand.x, hand.y, hand.z, tip.x, tip.y, tip.z, radius))

    print("REACH %s %.3f" % (name, reach))
    report_body_clearance(rig, name, last_frame)


# Проходит ли клинок сквозь тело <b>между</b> ключевыми кадрами. Проверять только ключи
# бесполезно: сквозь голову он проходил ровно на промежуточных кадрах, а в ключах был снаружи.
def report_body_clearance(rig, name, last_frame):
    scene = bpy.context.scene
    hand_bone = rig.pose.bones["RightHand"]
    rest = hand_bone.bone.matrix_local.to_3x3()
    worst = 0.0
    worst_frame = -1

    for frame in range(0, last_frame + 1):
        scene.frame_set(frame)
        hand, tip = measure(rig, rest)
        depth = max(
            body_penetration((hand.x, hand.y, hand.z)),
            blade_penetration((hand.x, hand.y, hand.z), (tip.x, tip.y, tip.z)))

        if depth > worst:
            worst = depth
            worst_frame = frame

    print("CLEARANCE %s худшее захождение в тело %.3f м на кадре %d" % (name, worst, worst_frame))


def export(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        axis_forward="-Z",
        axis_up="Y",
    )


def build_clip(name, factory):
    # Каждый клип собирается на своей копии арматуры: чужая анимация в сцене попадает
    # в бейк, и второй клип уехал бы вместе с первым.
    bpy.ops.wm.read_factory_settings(use_empty=True)

    rig_module = load_rig_module()
    rig, _ = rig_module.build()

    for bone in rig.pose.bones:
        bone.rotation_mode = "XYZ"

    clip = factory()

    print("SOLVING %s" % name)
    poses = build_poses(rig, clip)

    animated = animate(rig, name, poses, clip["last_frame"])

    print("CLIP %s BONES: %s" % (name, ",".join(animated)))
    report_arc(rig, name, poses, clip["active_end"], clip["last_frame"])

    path = "%s/%s.fbx" % (OUTPUT_DIR, name)
    export(path)

    print("CLIP EXPORTED: %s" % path)


def main():
    only = sys.argv[-1] if sys.argv[-1] in CLIPS else None

    for name, factory in CLIPS.items():
        if only is None or only == name:
            build_clip(name, factory)


if __name__ == "__main__":
    main()

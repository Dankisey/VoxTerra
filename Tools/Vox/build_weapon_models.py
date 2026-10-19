# Генерирует модели оружия и метательных предметов в формате .vox — катану, ножны, лук,
# колчан, стрелу, кинжал, корпус ловушки, дубину тролля и копьё гоблина.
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
#
# Длины пересчитаны 2026-08-29 под персонажа в 32 арт-вокселя (было 27): каждая длинная
# ось умножена на 32/27 и округлена. Сечения при этом НЕ трогали — они и так на визуальном
# минимуме, а против тела читается именно длина. Клинок от этого стал относительно тоньше,
# и это ровно то, чего просит катана.

import os

import vox_writer

VOXEL = 0.03125
OUTPUT_DIR = "Assets/_Project/Art/Weapons"

PALETTE = {
    1: (205, 210, 220, 255),  # сталь: клинок, наконечник, оковка
    2: (38, 38, 46, 255),     # тёмное: оплётка рукояти, лак ножен, тетива, оперение
    3: (150, 105, 62, 255),   # дерево: плечи лука, древко стрелы
    4: (112, 78, 46, 255),    # кожа: рукоять лука, колчан
    5: (198, 160, 72, 255),   # латунь: цуба, кольца
    6: (96, 68, 44, 255),     # кора дубины
    7: (66, 46, 31, 255),     # тёмные борозды коры
    8: (176, 136, 90, 255),   # светлый срез дерева: торец и обрубки сучьев
}

STEEL = 1
DARK = 2
WOOD = 3
LEATHER = 4
BRASS = 5
BARK = 6
BARK_GROOVE = 7
CUT_WOOD = 8


def write_vox(path, size, voxels):
    vox_writer.write_vox(path, size, voxels, vox_writer.palette_with(PALETTE))

    return len(voxels)


def fill(voxels, x_range, y_range, z_range, color):
    for x in x_range:
        for y in y_range:
            for z in z_range:
                voxels[(x, y, z)] = color


def katana():
    # Хват 16, цуба 1, клинок 42 = 59 вокселей = 1.84 м. Клинок в один воксель толщиной
    # (0.031 м) и три вглубь — плоский, как и положено односторонней катане.
    #
    # ДЛИНА ХВАТА ЗАДАНА КИСТЯМИ, А НЕ КАНОНОМ. Кисть персонажа — куб 0.25 м, катану
    # держат две, и меньше 0.5 м рукояти они физически не займут. Отсюда 16 вокселей.
    # Дальше уже канон: у настоящей катаны клинок относится к рукояти как 2.6 к 1,
    # и от рукояти в 0.5 м это даёт клинок в 1.31 м.
    #
    # Меч выходит длиной почти в рост персонажа, и это следствие, а не решение: наши
    # кисти вчетверо крупнее человеческих относительно тела. Уменьшить меч можно только
    # уменьшив кисти — тогда пересчитывается и то и другое.
    voxels = {}

    fill(voxels, range(1, 3), range(1, 4), range(0, 16), DARK)     # рукоять
    fill(voxels, range(0, 4), range(0, 5), range(16, 17), BRASS)   # цуба
    fill(voxels, range(1, 2), range(1, 4), range(17, 59), STEEL)   # клинок
    fill(voxels, range(2, 3), range(1, 4), range(17, 58), STEEL)   # обух

    return (4, 5, 59), voxels


def sheath():
    # Ножны на воксель длиннее клинка и на воксель шире: клинок обязан в них влезать.
    # Клинок ниже цубы — 43 вокселя, ножны сделаны 45: два вокселя запаса. Без запаса
    # кончик садится ровно на дно и проглядывает сквозь наконечник.
    #
    # На бедре такие ножны носить нельзя, и это посчитано, а не почувствовано: устье
    # у пояса сидит на высоте 0.49 м, и при любом наклоне ножны либо чиркают наконечником
    # по земле, либо торчат назад на 1.3 м. Поэтому катана переехала за спину — в каталоге
    # моделей она теперь висит на UpperChest по диагонали, устьем к левому плечу.
    voxels = {}

    fill(voxels, range(0, 3), range(0, 5), range(0, 45), DARK)
    fill(voxels, range(0, 3), range(0, 5), range(44, 45), BRASS)   # оковка устья
    fill(voxels, range(0, 3), range(0, 5), range(0, 1), BRASS)     # оковка наконечника

    return (3, 5, 45), voxels


def bow():
    # Плечи выгнуты от игрока. Тетиву всегда строит отображение: прямую у убранного
    # лука и натянутую к кисти во время позы. Поэтому каждому скину нужен один меш.
    # Высота 48
    # вокселей = 1.5 м — три четверти роста персонажа: на 1.125 м лук читался игрушечным.
    height = 48
    depth = 5
    voxels = {}
    middle = (height - 1) * 0.5

    for z in range(height):
        share = (z - middle) / middle
        offset = int(round((depth - 1) * (1.0 - share * share)))
        color = LEATHER if abs(z - middle) < 3.5 else WOOD

        fill(voxels, range(0, 2), range(offset, offset + 1), range(z, z + 1), color)

    return (2, depth, height), voxels


def quiver():
    # Тубус на пять вокселей в сечении и 17 в высоту, из него торчат три оперённых конца.
    voxels = {}

    fill(voxels, range(0, 5), range(0, 5), range(0, 17), LEATHER)
    fill(voxels, range(0, 5), range(0, 5), range(16, 17), DARK)     # горловина
    fill(voxels, range(0, 5), range(0, 5), range(0, 1), DARK)       # дно

    for x, y in ((1, 1), (3, 1), (2, 3)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(17, 21), WOOD)
        fill(voxels, range(x, x + 1), range(y, y + 1), range(20, 23), DARK)

    return (5, 5, 23), voxels


def arrow():
    # Стрела длиной 0.8125 м: при полном натяжении проходит через середину лука и
    # выходит наконечником дальше кисти с луком. Длинная ось — Z файла, то есть Y Unity.
    # Кратность Quadruple (0.015625 м), вдвое мельче остального оружия: стрела видна вблизи
    # и застревает в телах. Длина 52 и наконечник 6 вокселей сохраняют прежние 0.8125 и 0.09375 м.
    voxels = {}

    fill(voxels, range(3, 5), range(3, 5), range(0, 46), WOOD)      # древко
    fill(voxels, range(3, 5), range(3, 5), range(0, 2), DARK)       # хвостовик
    fill(voxels, range(3, 5), range(3, 5), range(44, 46), STEEL)    # втулка

    # Две скрещенные лопасти оперения, скошенные к острию.
    for z in range(3, 15):
        reach = 3 if z < 10 else 3 - (z - 9) // 2
        fill(voxels, range(3 - reach, 3), range(3, 5), range(z, z + 1), DARK)
        fill(voxels, range(5, 5 + reach), range(3, 5), range(z, z + 1), DARK)
        fill(voxels, range(3, 5), range(3 - reach, 3), range(z, z + 1), DARK)
        fill(voxels, range(3, 5), range(5, 5 + reach), range(z, z + 1), DARK)

    # Плоский наконечник сужается к острию.
    for z, half_width in zip(range(46, 52), (3, 3, 2, 2, 1, 1)):
        fill(voxels, range(4 - half_width, 4 + half_width), range(3, 5), range(z, z + 1), STEEL)

    return (8, 8, 52), voxels


def dagger():
    # Метательный кинжал длиной 0.4375 м: 14 вокселей. Рукоять 4, оковка 1, клинок 9.
    #
    # Коротким он сделан нарочно — это метательный нож, и рядом с катаной в 1.84 м он обязан
    # читаться как другой предмет с первого кадра. Сечение как у клинка катаны: один воксель
    # толщиной и три вглубь, то есть плоский.
    #
    # Длинная ось — Z файла, то есть Y в Unity: отображение доворачивает снаряд через
    # FromToRotation(Vector3.up, velocity), и по этой же оси нарисована стрела.
    voxels = {}

    fill(voxels, range(1, 2), range(1, 4), range(0, 4), DARK)       # рукоять
    fill(voxels, range(0, 3), range(0, 5), range(4, 5), BRASS)      # оковка
    fill(voxels, range(1, 2), range(1, 4), range(5, 12), STEEL)     # клинок
    fill(voxels, range(1, 2), range(2, 3), range(12, 14), STEEL)    # острие

    return (3, 5, 14), voxels


def trap():
    # Корпус ловушки: приплюснутая шайба с четырьмя шипами по сторонам, 0.25 м в поперечнике.
    #
    # Пока она летит, это снаряд; упав, она превращается в зону, и её область рисует уже
    # отображение зон. Поэтому модель нужна компактная и узнаваемая в полёте, а не подробная:
    # с семи метров от неё видно силуэт и цвет.
    #
    # Пивот у неё центральный (задан в .vox.meta): в полёте шайба крутится вокруг себя,
    # и низ модели началом координат тут ни при чём.
    voxels = {}

    fill(voxels, range(1, 7), range(1, 7), range(1, 3), DARK)       # корпус
    fill(voxels, range(2, 6), range(2, 6), range(0, 1), LEATHER)    # дно
    fill(voxels, range(2, 6), range(2, 6), range(3, 4), BRASS)      # крышка

    for x, y in ((0, 3), (0, 4), (7, 3), (7, 4)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(1, 3), STEEL)

    for x, y in ((3, 0), (4, 0), (3, 7), (4, 7)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(1, 3), STEEL)

    return (8, 8, 4), voxels


def club():
    # Дубина тролля из ствола дерева: 72 вокселя = 2.25 м в размере арматуры тролля, которая
    # стоит в мире вдвое крупнее, — в руке тролля это 4.5 м. Рукоять тоньше, к концу ствол толще,
    # кора в бороздах, обрубки сучьев светлым срезом наружу, торец — светлое кольцо.
    #
    # Сечение растёт ступенями от 6 у рукояти до 12 у конца. Начало модели — низ рукояти:
    # пивот хвата задан в .vox.meta у середины кулака (его ставит TrollContentBuilder).
    length = 72
    width = 12
    handle_side = 6
    handle_length = 21
    step_length = 7
    voxels = {}

    for z in range(length):
        side = handle_side if z < handle_length else min(width, handle_side + (z - handle_length) // step_length + 1)
        low = (width - side) // 2

        for x in range(low, low + side):
            for y in range(low, low + side):
                corner = (x in (low, low + side - 1)) and (y in (low, low + side - 1))

                if corner and side > handle_side:
                    continue

                groove = (x + y * 3 + z) % 5 == 0
                voxels[(x, y, z)] = BARK_GROOVE if groove else BARK

    # Торец ствола: светлое дерево по краю верхнего слоя.
    for (x, y, z), color in list(voxels.items()):
        if z == length - 1:
            voxels[(x, y, z)] = CUT_WOOD

    # Обрубки сучьев торчат из ствола в разные стороны.
    for x, y, z in ((width, 4, 36), (-1, 6, 46), (4, width, 57), (6, -1, 64)):
        voxels[(x, y, z)] = CUT_WOOD

    shifted = {(x + 1, y + 1, z): color for (x, y, z), color in voxels.items()}

    return (width + 2, width + 2, length), shifted


def spear():
    # Копьё гоблина: 72 вокселя = 2.25 м в размере арматуры гоблина, которая стоит в мире в 0.72 —
    # в руке это около 1.6 м. Грубое: кривое древко 2 × 2, кожаные обмотки под хватами, тёмная тряпка
    # под листовидным наконечником, чуть смещённым вбок — кузнец гоблинский. Цвета — из общей палитры:
    # новый цвет переписал бы файлы всех моделей.
    #
    # Начало модели — торец древка. Пивот хвата ведущей (передней) кисти задан в .vox.meta,
    # его ставит GoblinSpearmanContentBuilder; задняя кисть держит древко ближе к торцу.
    shaft_length = 58
    head_length = 14
    width = 6
    shaft_low = 2
    voxels = {}

    for z in range(shaft_length):
        bend = 1 if 20 <= z < 38 else 0
        wrapped = 14 <= z < 18 or 34 <= z < 38

        for x in range(shaft_low, shaft_low + 2):
            for y in range(shaft_low + bend, shaft_low + bend + 2):
                voxels[(x, y, z)] = LEATHER if wrapped else WOOD

    for z in range(shaft_length - 4, shaft_length):
        fill(voxels, range(shaft_low - 1, shaft_low + 3), range(shaft_low - 1, shaft_low + 3), range(z, z + 1), DARK)

    # Лист наконечника: шире у основания, сужается к острию, ребро по середине.
    for step in range(head_length):
        z = shaft_length + step
        half = 0 if step >= head_length - 3 else (1 if step >= head_length - 7 else 2)
        tilt = 1 if step >= head_length - 5 else 0

        for x in range(shaft_low - half + tilt, shaft_low + 2 + half + tilt):
            fill(voxels, range(x, x + 1), range(shaft_low, shaft_low + 2), range(z, z + 1), STEEL)

    return (width, width, shaft_length + head_length), voxels


# Размер вокселя каждой модели обязан совпадать с кратностью _detail в её .vox.meta.
FINE_VOXEL = 0.015625

MODELS = {
    "Katana": (katana, VOXEL),
    "Sheath": (sheath, VOXEL),
    "Bow": (bow, VOXEL),
    "Quiver": (quiver, VOXEL),
    "Arrow": (arrow, FINE_VOXEL),
    "Dagger": (dagger, VOXEL),
    "Trap": (trap, VOXEL),
    "Club": (club, VOXEL),
    "Spear": (spear, VOXEL),
}


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    for name, (builder, voxel) in MODELS.items():
        size, voxels = builder()
        path = os.path.join(OUTPUT_DIR, name + ".vox")
        packed = [(x, y, z, color) for (x, y, z), color in sorted(voxels.items())]
        count = write_vox(path, size, packed)

        print("WEAPON %s size=%s voxels=%d meters=%.4f x %.4f x %.4f"
              % (name, size, count, size[0] * voxel, size[2] * voxel, size[1] * voxel))


if __name__ == "__main__":
    main()

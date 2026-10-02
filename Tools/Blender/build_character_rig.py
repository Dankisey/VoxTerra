# Собирает арматуру персонажа и выгоняет её в FBX без меша.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_character_rig.py
#
# Почему скриптом, а не руками в Blender: арматура — это два десятка костей с точными
# координатами и именами под Unity Humanoid, то есть чистые числа. Скрипт лежит в репозитории,
# перезапускается за две секунды и диффится; подтянутая мышкой кость — нет. Пропорции правятся
# правкой констант ниже, а не подтягиванием костей.
#
# Оси Blender: X — вправо, Y — вглубь, Z — вверх. Таблица костей ниже набрана в этих осях:
# персонаж стоит ступнями в нуле и смотрит в -Y.
#
# А вот в FBX кости уезжают уже В ОСЯХ UNITY, и это обязательно — см. to_unity_axes()
# и поворот арматуры перед экспортом. Пересказ причины: аниматор пишет гуманоидную позу
# в системе координат корня FBX, поворот на самом корне не учитывая. Пока Blender вешал
# на корень свой -90° по X, поза покоя от этого поворота выигрывала и выглядела правильно,
# а любой ретаргетнутый клип — нет, и персонаж заваливался набок. Проверено на клипе
# с Mixamo: на своей арматуре (корень единичный) он стоит, на нашей падал.

import math
import sys
import bpy
from mathutils import Vector

OUTPUT_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx"
RIG_NAME = "CharacterRig"

# Рост и пропорции. Все числа кратны арт-вокселю 0.0625 м или его половине — иначе меш
# части, у которого пивот стоит на кости, не ложится на воксельную сетку и висит
# в полувокселе от земли.
#
# Рост 2.0 = ровно 32 арт-вокселя. Прежние 27 вокселей (1.6875 м) отменены 2026-08-29:
# персонажа увеличили, а 32 — единственное круглое число вокселей рядом с двумя метрами.
# Пропорции пересчитаны из прежних умножением на 32/27 и округлением к сетке вокселя,
# поэтому силуэт остался тем, который пользователь принял глазами 2026-08-25. Заметно
# сместились две вещи: голова стала 12 вокселей вместо 10 (37.5% роста против 37.0%)
# и перепад «таз — щиколотка» 4 вокселя вместо 3 — щиколотка осталась на двух вокселях,
# иначе двухвоксельная стопа перестаёт ложиться подошвой ровно в ноль.
#
# Таз поднят на два арт-вокселя 2026-08-30: было 0.375, стало 0.5, то есть ноги выросли
# с 18.75% роста до 25%. Причина не в силуэте, а в походке: частота шагов выводится из вылета
# ноги, и на скорости бега 6 м/с короткие ноги давали восемь шагов в секунду — мельтешение.
# После правки замер даёт 5.5 шага в секунду при том же вылете. Плечи, ключицы и все кости рук
# при этом не тронуты намеренно — двигался только низ торса, а спина перераспределена
# по четырём равным сегментам от таза до шеи.
#
# Вместе с тазом обязан укоротиться и меш торса: он крепится нижней гранью к кости Hips
# и тянется до низа головы. Torso.vox поэтому 12 слоёв вместо 14. Не укоротишь — торс
# залезет в голову ровно на два вокселя.

# Высота формы столкновений с ростом арматуры больше НЕ совпадает: она на воксель ниже,
# 1.9375 м. Персонаж ростом ровно в два блока не проходит под потолком в два блока,
# а расхождение визуала и коробки — нормальное положение вещей, см. «Рост персонажа»
# в .claude/decisions.md. Правишь HEIGHT — правь CharacterRigConstants.RIG_HEIGHT:
# связи между этими числами нет, её держит тест CharacterCatalogAssetTests.
HEIGHT = 2.0
HEAD_TOP = HEIGHT
NECK_TOP = 1.25          # низ головы, он же верх торса: голова = 2.0 - 1.25 = 0.75
NECK_BOTTOM = 1.125
UPPER_CHEST_BOTTOM = 0.875
CHEST_BOTTOM = 0.75
SPINE_BOTTOM = 0.625
PELVIS = 0.5             # низ торса, начало костей ног, корень таза

KNEE = 0.3125
ANKLE = 0.125            # верх стопы: стопа ровно 2 вокселя, её низ ложится в ноль
TOE_HEIGHT = 0.0625
TOE_FORWARD = -0.21875   # -Y: персонаж смотрит вперёд
LEG_SIDE = 0.15625

SHOULDER_HEIGHT = 1.125
CLAVICLE_SIDE = 0.03125
SHOULDER_SIDE = 0.15625
ELBOW_SIDE = 0.40625
WRIST_SIDE = 0.65625
HAND_TIP_SIDE = 0.8125
WEAPON_SOCKET_SIDE = 0.875

# Кость: имя, родитель, начало, конец. Порядок важен — родитель обязан быть создан раньше.
# Имена взяты в написании слотов Unity Humanoid: автомаппер раскладывает их по слотам сам,
# а ретаргет чужих клипов идёт через аватар, поэтому mixamo-имена тут не нужны.
def bone_table():
    bones = [
        ("Hips", None, (0, 0, PELVIS), (0, 0, SPINE_BOTTOM)),
        ("Spine", "Hips", (0, 0, SPINE_BOTTOM), (0, 0, CHEST_BOTTOM)),
        ("Chest", "Spine", (0, 0, CHEST_BOTTOM), (0, 0, UPPER_CHEST_BOTTOM)),
        ("UpperChest", "Chest", (0, 0, UPPER_CHEST_BOTTOM), (0, 0, NECK_BOTTOM)),
        ("Neck", "UpperChest", (0, 0, NECK_BOTTOM), (0, 0, NECK_TOP)),
        ("Head", "Neck", (0, 0, NECK_TOP), (0, 0, HEAD_TOP)),
    ]

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        bones += [
            (side + "Shoulder", "UpperChest",
             (sign * CLAVICLE_SIDE, 0, SHOULDER_HEIGHT), (sign * SHOULDER_SIDE, 0, SHOULDER_HEIGHT)),
            (side + "UpperArm", side + "Shoulder",
             (sign * SHOULDER_SIDE, 0, SHOULDER_HEIGHT), (sign * ELBOW_SIDE, 0, SHOULDER_HEIGHT)),
            (side + "LowerArm", side + "UpperArm",
             (sign * ELBOW_SIDE, 0, SHOULDER_HEIGHT), (sign * WRIST_SIDE, 0, SHOULDER_HEIGHT)),
            (side + "Hand", side + "LowerArm",
             (sign * WRIST_SIDE, 0, SHOULDER_HEIGHT), (sign * HAND_TIP_SIDE, 0, SHOULDER_HEIGHT)),
            (side + "UpperLeg", "Hips",
             (sign * LEG_SIDE, 0, PELVIS), (sign * LEG_SIDE, 0, KNEE)),
            (side + "LowerLeg", side + "UpperLeg",
             (sign * LEG_SIDE, 0, KNEE), (sign * LEG_SIDE, 0, ANKLE)),
            (side + "Foot", side + "LowerLeg",
             (sign * LEG_SIDE, 0, ANKLE), (sign * LEG_SIDE, TOE_FORWARD, TOE_HEIGHT)),
        ]

    # Точка крепления оружия. Гуманоидным слотом не является, живёт в иерархии как обычная
    # кость и понадобится в M5.
    bones.append(("WeaponSocket", "RightHand",
                  (-HAND_TIP_SIDE, 0, SHOULDER_HEIGHT), (-WEAPON_SOCKET_SIDE, 0, SHOULDER_HEIGHT)))

    return bones


# Точка из таблицы — в оси Unity. Вверх становится Y, «вперёд» персонажа (-Y в таблице)
# становится +Z, X остаётся как есть.
#
# X не переворачиваем намеренно: экспортёр зеркалил его сам, пока делал свою конверсию осей,
# а мы эту конверсию гасим поворотом арматуры. Перевернёшь — получишь зеркального персонажа
# с левой кистью в +X, и заметно это будет только по тому, что оружие окажется не в той руке.
def to_unity_axes(point):
    x, forward, up = point

    return (x, up, -forward)


# Таблица костей и имя приходят параметрами затем, что этой же сборкой пользуются
# арматуры других существ (build_werewolf_rig.py, build_winged_rig.py): правила осей и экспорта у всех одни,
# и вторая их копия разъехалась бы с первой на первой же правке.
def build(bones=None, name=RIG_NAME):
    bpy.ops.wm.read_factory_settings(use_empty=True)

    armature = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name, armature)

    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    created = {}

    for bone_name, parent, head, tail in (bones if bones is not None else bone_table()):
        bone = armature.edit_bones.new(bone_name)
        bone.head = Vector(to_unity_axes(head))
        bone.tail = Vector(to_unity_axes(tail))
        bone.roll = 0.0

        if parent is not None:
            bone.parent = created[parent]
            # Связь без "connected": сустав общий, но кость можно двигать независимо,
            # а процедурная локомоция ставит эффекторы напрямую.
            bone.use_connect = False

        created[bone_name] = bone

    bpy.ops.object.mode_set(mode="OBJECT")

    # Арматура доворачивается на +90° по X, и конверсия осей экспортёра (-90° по X) её гасит:
    # в FBX корень приезжает с единичным поворотом. Данные при этом уже в осях Unity,
    # потому что таблицу перевёл to_unity_axes.
    #
    # Убрать поворот корня иначе не получается. Проверено и не помогло: bake_space_transform
    # в экспортёре, Bake Axis Conversion в импортёре Unity (он ещё и зеркалит скелет),
    # аниматор на обёртке с единичным поворотом, авторинг в осях Unity без этого доворота
    # (тогда -90° получает уже поза покоя). Подробности — .claude/pitfalls/character-art.md.
    rig.rotation_euler = (math.radians(90.0), 0.0, 0.0)

    return rig, armature


def export(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"ARMATURE"},
        add_leaf_bones=False,   # иначе у каждой кости появится лишний ребёнок "_end"
        bake_anim=False,
        apply_scale_options="FBX_SCALE_ALL",
        global_scale=1.0,
        axis_forward="-Z",
        axis_up="Y",
    )


def main():
    path = sys.argv[-1] if sys.argv[-1].endswith(".fbx") else OUTPUT_PATH

    rig, armature = build()

    print("RIG BONES:", len(armature.bones))
    print("RIG NAMES:", ",".join(bone.name for bone in armature.bones))

    export(path)

    print("RIG EXPORTED:", path)


# Скрипт умеет две вещи: собраться сам из терминала и отдать свою арматуру соседнему
# скрипту. Второе нужно клипам: они авторятся на этой же арматуре, и второй её копии
# в репозитории быть не должно — она разъедется с первой на первой же правке пропорций.
if __name__ == "__main__":
    main()

# Собирает арматуру волколака и выгоняет её в FBX без меша.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_werewolf_rig.py
#
# Оси, экспорт и доворот корня — из скрипта персонажа. Здесь только числа и таблица костей.
# Оси Blender: X — вправо, Y — вглубь, Z — вверх; существо смотрит в -Y, корень — точка на земле
# посередине между поясами. Левые кости набраны в +X: экспортёр зеркалит X, и в Unity они
# оказываются слева.
#
# Четыре ноги на двух поясах: на них настроен и проверен шагатель. Загривок высокий, морда длинная,
# есть кость нижней челюсти Jaw — ребёнок головы с шарниром у основания черепа; пасть открывается
# поворотом этой кости вокруг оси вправо. Хвост — своя кость Tail от заднего края крупа: её качает
# процедурный слой, и хвост ходит, не утаскивая за собой торс.
#
# Правишь числа здесь — правь WerewolfRigConstants: связь держат тесты WerewolfLegsAssetTests
# и WerewolfAssetTests. Правишь шею, голову, челюсть или хвост — правь и начала костей
# в Tools/Vox/build_werewolf_parts.py: части висят ровно в начале своих костей.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

import build_character_rig as base

OUTPUT_PATH = "Assets/_Project/Art/Rigs/WerewolfRig.fbx"
RIG_NAME = "WerewolfRig"

# Все числа кратны арт-вокселю 0.0625 м — по той же причине, что у персонажа.
JOINT = 0.625            # высота плечевого и тазового суставов
KNEE = 0.375
ANKLE = 0.125
TOE_HEIGHT = 0.0625
TOE_FORWARD = -0.125     # -Y: носок смотрит вперёд
GIRDLE = 0.5
LEG_SIDE = 0.1875

CHEST_FRONT = 0.625
NECK_BASE_FORWARD = 0.625    # основание шеи — перед холкой, на середине высоты торса
NECK_BASE_HEIGHT = 0.75
HEAD_JOINT_FORWARD = 0.8125  # затылок: голова качается на шее отсюда
HEAD_JOINT_HEIGHT = 0.9375
HEAD_FRONT = 1.0625
JAW_HINGE_FORWARD = 0.875    # шарнир челюсти — под черепом, у задней границы пасти
JAW_HINGE_HEIGHT = 0.8125
JAW_TIP_FORWARD = 1.25
JAW_TIP_HEIGHT = 0.75
TAIL_BASE_BACK = 0.6875      # корень хвоста — задний край крупа, клеткой ниже его верха
TAIL_BASE_HEIGHT = 0.8125
TAIL_TIP_BACK = 1.125        # кончик висячего хвоста назад и вниз
TAIL_TIP_HEIGHT = 0.3125


def bone_table():
    bones = [
        ("Hips", None, (0, GIRDLE, JOINT), (0, 0, JOINT)),
        ("Spine", "Hips", (0, 0, JOINT), (0, -GIRDLE, JOINT)),
        ("Chest", "Spine", (0, -GIRDLE, JOINT), (0, -CHEST_FRONT, JOINT)),
        ("Neck", "Chest", (0, -NECK_BASE_FORWARD, NECK_BASE_HEIGHT), (0, -HEAD_JOINT_FORWARD, HEAD_JOINT_HEIGHT)),
        ("Head", "Neck", (0, -HEAD_JOINT_FORWARD, HEAD_JOINT_HEIGHT), (0, -HEAD_FRONT, HEAD_JOINT_HEIGHT)),
        ("Jaw", "Head", (0, -JAW_HINGE_FORWARD, JAW_HINGE_HEIGHT), (0, -JAW_TIP_FORWARD, JAW_TIP_HEIGHT)),
        ("Tail", "Hips", (0, TAIL_BASE_BACK, TAIL_BASE_HEIGHT), (0, TAIL_TIP_BACK, TAIL_TIP_HEIGHT)),
    ]

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        x = sign * LEG_SIDE

        for prefix, parent, y in ((side + "Front", "Chest", -GIRDLE), (side, "Hips", GIRDLE)):
            bones += [
                (prefix + "UpperLeg", parent, (x, y, JOINT), (x, y, KNEE)),
                (prefix + "LowerLeg", prefix + "UpperLeg", (x, y, KNEE), (x, y, ANKLE)),
                (prefix + "Foot", prefix + "LowerLeg", (x, y, ANKLE), (x, y + TOE_FORWARD, TOE_HEIGHT)),
            ]

    return bones


def main():
    path = sys.argv[-1] if sys.argv[-1].endswith(".fbx") else OUTPUT_PATH

    rig, armature = base.build(bone_table(), RIG_NAME)

    print("RIG BONES:", len(armature.bones))
    print("RIG NAMES:", ",".join(bone.name for bone in armature.bones))

    base.export(path)

    print("RIG EXPORTED:", path)


main()

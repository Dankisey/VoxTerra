# Собирает арматуру крылатого (летучая мышь) и выгоняет её в FBX без меша.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_winged_rig.py
#
# Оси, экспорт и доворот корня — из скрипта персонажа, как у волколака. Здесь только
# числа и таблица костей.
#
# Оси Blender: X — вправо, Y — вглубь, Z — вверх. Существо смотрит в -Y, корень — точка
# под тазом на высоте стоп. Левые кости набраны в +X: экспортёр зеркалит X, и в Unity они
# оказываются слева (так же и в build_werewolf_rig.py).
#
# Крыло лежит в позе покоя расправленным и горизонтальным, три кости по передней кромке:
# плечо, предплечье и кисть с пальцами. Взмах — поворот вокруг оси вперёд через начало
# кости, и перепонка, которая крепится к кости передней кромкой, гнётся по этой же линии.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

import build_character_rig as base

OUTPUT_PATH = "Assets/_Project/Art/Rigs/WingedRig.fbx"
RIG_NAME = "WingedRig"

# Все числа кратны арт-вокселю 0.0625 м, по той же причине, что у персонажа.
#
# Правишь число здесь — правь WingedRigConstants в коде: связи между ними нет,
# её держит тест WingedAssetTests.
HIP = 0.3125             # высота таза над стопами, 5 вокселей: лапки висят под телом
KNEE = 0.1875
ANKLE = 0.0625
LEG_SIDE = 0.0625
TOE_FORWARD = -0.0625

TAIL_END = 0.1875        # таз от хвостового края тела к середине
BODY_MIDDLE = 0.0625
CHEST_FRONT = -0.125
NECK = -0.25
HEAD_FRONT = -0.4375

WING_ROOT_Y = -0.1875    # крылья растут из груди
WING_HEIGHT = 0.375      # на воксель выше таза: спина, а не бока
WING_ROOT_SIDE = 0.125
ELBOW_SIDE = 0.5
WRIST_SIDE = 0.9375
WING_TIP_SIDE = 1.25     # полуразмах крыльев, 20 вокселей


def bone_table():
    bones = [
        ("Hips", None, (0, TAIL_END, HIP), (0, BODY_MIDDLE, HIP)),
        ("Spine", "Hips", (0, BODY_MIDDLE, HIP), (0, CHEST_FRONT, HIP)),
        ("Chest", "Spine", (0, CHEST_FRONT, HIP), (0, NECK, HIP)),
        ("Head", "Chest", (0, NECK, HIP), (0, HEAD_FRONT, HIP)),
    ]

    for side, sign in (("Left", 1.0), ("Right", -1.0)):
        leg_x = sign * LEG_SIDE

        bones += [
            (side + "UpperLeg", "Hips", (leg_x, TAIL_END, HIP), (leg_x, TAIL_END, KNEE)),
            (side + "LowerLeg", side + "UpperLeg", (leg_x, TAIL_END, KNEE), (leg_x, TAIL_END, ANKLE)),
            (side + "Foot", side + "LowerLeg", (leg_x, TAIL_END, ANKLE), (leg_x, TAIL_END + TOE_FORWARD, 0.0)),
        ]

        root = (sign * WING_ROOT_SIDE, WING_ROOT_Y, WING_HEIGHT)
        elbow = (sign * ELBOW_SIDE, WING_ROOT_Y, WING_HEIGHT)
        wrist = (sign * WRIST_SIDE, WING_ROOT_Y, WING_HEIGHT)
        tip = (sign * WING_TIP_SIDE, WING_ROOT_Y, WING_HEIGHT)

        bones += [
            (side + "WingUpper", "Chest", root, elbow),
            (side + "WingLower", side + "WingUpper", elbow, wrist),
            (side + "WingTip", side + "WingLower", wrist, tip),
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

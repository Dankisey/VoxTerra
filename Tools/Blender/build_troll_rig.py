# Собирает арматуру тролля и выгоняет её в FBX без меша.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_troll_rig.py
#
# Оси, экспорт и доворот корня — из скрипта персонажа. Здесь только числа и таблица костей.
# Оси Blender: X — вправо, Y — вглубь, Z — вверх; тролль смотрит в -Y, ступни в нуле.
#
# Тролль — гуманоид: имена костей те же, что у персонажа, поэтому шагатель, позы и сборщик кадра
# общие. Свои у него только пропорции: низкий таз, толстый корпус, высокие широкие плечи, длинные
# руки и голова, вынесенная вперёд над грудью. Плюс кость Belly — пузо перед корпусом; её качает
# процедурный слой, и пузо подпрыгивает, не утаскивая за собой торс.
#
# Числа набраны в росте обычного человека, 2.0: префаб арматуры увеличивает тролля целиком
# (TrollContentBuilder.MODEL_SCALE), и позы, заданные для обычного роста, растут вместе с ним.
# Пропорции задают кости, масштаб их не меняет. Все числа кратны половине арт-вокселя
# 0.03125: части тролля нарисованы этим вокселем и после увеличения ложатся на общую
# сетку 0.0625 м.
#
# Правишь числа здесь — правь TrollVoxelParts: части висят ровно в началах своих костей,
# а торс по высоте равен расстоянию от таза до низа головы.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

import build_character_rig as base

OUTPUT_PATH = "Assets/_Project/Art/Rigs/TrollRig.fbx"
RIG_NAME = "TrollRig"

HEAD_TOP = 2.0
HEAD_FORWARD = -0.125        # -Y: голова вынесена вперёд, тролль сутулится
JAW_FORWARD = -0.0625
JAW_HEIGHT = 1.625
JAW_TIP_FORWARD = -0.40625
NECK_TOP = 1.5625            # низ головы, он же верх торса
NECK_BOTTOM = 1.4375
UPPER_CHEST_BOTTOM = 1.25
CHEST_BOTTOM = 1.0
SPINE_BOTTOM = 0.6875
PELVIS = 0.375               # низ торса, начало костей ног, корень таза

KNEE = 0.25
ANKLE = 0.125
TOE_HEIGHT = 0.0625
TOE_FORWARD = -0.25
LEG_SIDE = 0.3125

SHOULDER_HEIGHT = 1.375
CLAVICLE_SIDE = 0.0625
SHOULDER_SIDE = 0.625        # край корпуса: плечи такой же ширины, как пузатый торс
ELBOW_SIDE = 1.0625
WRIST_SIDE = 1.5
HAND_TIP_SIDE = 1.625
WEAPON_SOCKET_SIDE = 1.6875

BELLY_HEIGHT = 0.75          # середина пуза
BELLY_FORWARD = -0.28125     # задняя грань пуза — внутри передней стенки торса
BELLY_TIP_FORWARD = -0.5


def bone_table():
    bones = [
        ("Hips", None, (0, 0, PELVIS), (0, 0, SPINE_BOTTOM)),
        ("Spine", "Hips", (0, 0, SPINE_BOTTOM), (0, 0, CHEST_BOTTOM)),
        ("Chest", "Spine", (0, 0, CHEST_BOTTOM), (0, 0, UPPER_CHEST_BOTTOM)),
        ("UpperChest", "Chest", (0, 0, UPPER_CHEST_BOTTOM), (0, 0, NECK_BOTTOM)),
        ("Neck", "UpperChest", (0, 0, NECK_BOTTOM), (0, HEAD_FORWARD, NECK_TOP)),
        ("Head", "Neck", (0, HEAD_FORWARD, NECK_TOP), (0, HEAD_FORWARD, HEAD_TOP)),
        ("Jaw", "Head", (0, JAW_FORWARD, JAW_HEIGHT), (0, JAW_TIP_FORWARD, JAW_HEIGHT)),
        # Пузо висит на позвоночнике, а не на тазе: наклон корпуса уносит его вместе с торсом.
        ("Belly", "Spine", (0, BELLY_FORWARD, BELLY_HEIGHT), (0, BELLY_TIP_FORWARD, BELLY_HEIGHT)),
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

    bones.append(("WeaponSocket", "RightHand",
                  (-HAND_TIP_SIDE, 0, SHOULDER_HEIGHT), (-WEAPON_SOCKET_SIDE, 0, SHOULDER_HEIGHT)))

    return bones


def main():
    path = sys.argv[-1] if sys.argv[-1].endswith(".fbx") else OUTPUT_PATH

    rig, armature = base.build(bone_table(), RIG_NAME)

    print("RIG BONES:", len(armature.bones))
    print("RIG NAMES:", ",".join(bone.name for bone in armature.bones))

    base.export(path)

    print("RIG EXPORTED:", path)


main()

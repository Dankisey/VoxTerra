# Собирает арматуру четвероногого и выгоняет её в FBX без меша.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_quadruped_rig.py
#
# Оси, экспорт и доворот корня — те же, что у персонажа, и берутся из его скрипта, а не
# копируются: причина доворота описана там, и вторая копия разъехалась бы с первой.
# Здесь живут только числа и таблица костей.
#
# Оси Blender: X — вправо, Y — вглубь, Z — вверх. Существо стоит ступнями в нуле
# и смотрит в -Y. Корень — точка на земле ровно посередине между поясами.
#
# Левые кости набраны в +X, и в Unity они оказываются в -X, то есть действительно слева
# от существа, смотрящего вперёд: экспортёр зеркалит X, гася свою конверсию осей (см.
# to_unity_axes в скрипте персонажа). Проверено импортом, а не рассуждением: с -X в таблице
# левые ноги приехали справа. У персонажа «левые» кости в Unity стоят справа, но там это
# ни на что не влияет — стопы ставит шагатель прямо в точки мира и сторону считает сам.

import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))

import build_character_rig as base

OUTPUT_PATH = "Assets/_Project/Art/Rigs/QuadrupedRig.fbx"
RIG_NAME = "QuadrupedRig"

# Все числа кратны арт-вокселю 0.0625 м — по той же причине, что у персонажа: меш части,
# у которого пивот стоит на кости, иначе висит в полувокселе от земли.
#
# Правишь число здесь — правь QuadrupedRigConstants в коде: связи между ними нет,
# её держит тест QuadrupedAssetTests.
JOINT = 0.625            # высота плечевого и тазового суставов, 10 вокселей
KNEE = 0.375
ANKLE = 0.125            # верх стопы: стопа в 2 вокселя ложится подошвой в ноль
TOE_HEIGHT = 0.0625
TOE_FORWARD = -0.125     # -Y: носок смотрит вперёд
GIRDLE = 0.5             # пояса в полуметре впереди и позади корня, 8 вокселей
LEG_SIDE = 0.1875        # ноги в трёх вокселях от средней линии

CHEST_FRONT = GIRDLE + 0.125
NECK_TOP = 0.875
HEAD_FRONT = 1.0
NECK_FRONT = 0.75
TAIL_BACK = 0.875
TAIL_TOP = 0.75


def bone_table():
    bones = [
        # Позвоночник идёт от заднего пояса вперёд: таз — корень всей иерархии, как у персонажа.
        ("Hips", None, (0, GIRDLE, JOINT), (0, 0, JOINT)),
        ("Spine", "Hips", (0, 0, JOINT), (0, -GIRDLE, JOINT)),
        ("Chest", "Spine", (0, -GIRDLE, JOINT), (0, -CHEST_FRONT, JOINT)),
        ("Neck", "Chest", (0, -CHEST_FRONT, JOINT), (0, -NECK_FRONT, NECK_TOP)),
        ("Head", "Neck", (0, -NECK_FRONT, NECK_TOP), (0, -HEAD_FRONT, NECK_TOP)),
        ("Tail", "Hips", (0, GIRDLE, JOINT), (0, TAIL_BACK, TAIL_TOP)),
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

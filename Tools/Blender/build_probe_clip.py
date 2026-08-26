# Собирает клип-пробник: чужую арматуру человеческих пропорций с замахом мечом
# и выгоняет её в FBX вместе с анимацией.
#
# Запуск из корня репозитория:
#   "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" --background --python Tools/Blender/build_probe_clip.py
#
# Зачем это вообще. Веха M5 положит на связку «чужой клип → наш аватар» весь бой, и проверить
# связку надо до того, а не после. Проверять её нашим же клипом бессмысленно: весь риск ретаргета
# в том, что пропорции чужие. Поэтому арматура здесь нарочно человеческая — рост 1.8 м, голова
# 13% роста, длинные ноги, — а наша мультяшная, с головой в 37% роста. Ляжет этот клип
# на нашего персонажа осмысленно — ляжет и любой другой.
#
# Почему не клип с Mixamo. Его нельзя скачать без входа в аккаунт, а тест на детерминизм
# позы требует клип в репозитории. Сгенерированный скриптом пробник диффится, повторяется
# за две секунды и ничего ни у кого не спрашивает. Клип с Mixamo это не отменяет: подставить
# его в тот же контроллер можно в любой момент, ничего в коде не меняя.
#
# Имена костей — в написании слотов Unity Humanoid, как и у нашей арматуры: автомаппер
# раскладывает их по слотам сам, аватар получается свой, и ретаргет идёт через аватары.
#
# Оси Blender: X — вправо, Y — вглубь, Z — вверх. Персонаж смотрит в -Y.
#
# ИЗВЕСТНАЯ БЕДА ЭТОГО ПРОБНИКА: на нашем персонаже он кладёт его набок, и на своей
# арматуре тоже. Причина не в аватаре и не в коде: Blender вешает поворот осей -90° по X
# на корень FBX, а аниматор пишет гуманоидную позу в системе координат этого же корня,
# поворот на нём не учитывая. Поза покоя от корня выигрывает, анимация — нет, и они
# расходятся ровно на этот поворот. Перепробовано и не помогло: bake_space_transform
# в экспортёре, Bake Axis Conversion в импортёре Unity (он ещё и зеркалит скелет),
# аниматор на обёртке с единичным поворотом, авторинг костей сразу в осях Unity.
#
# Клип с Mixamo этой беды не имеет: там FBX авторится Y-вверх с единичным корнем.
# Пробник остаётся в репозитории как фикстура теста детерминизма позы — для неё
# ориентация не важна.


import math
import sys
import bpy
from mathutils import Vector

OUTPUT_PATH = "Assets/_Project/Art/Anims/SwordSwingProbe.fbx"
RIG_NAME = "ProbeRig"
ACTION_NAME = "SwordSwing"

FRAME_RATE = 30
LAST_FRAME = 30

# Пропорции нарочно человеческие и нарочно не наши. Кратность арт-вокселю здесь не нужна:
# на этой арматуре ничего не рисуется, она существует ради одного клипа.
HEIGHT = 1.8
HEAD_TOP = HEIGHT
NECK_TOP = 1.5675           # низ головы: голова 0.2325 = 13% роста
NECK_BOTTOM = 1.47
UPPER_CHEST_BOTTOM = 1.31
CHEST_BOTTOM = 1.18
SPINE_BOTTOM = 1.05
PELVIS = 0.95               # таз выше половины роста: ноги длинные

KNEE = 0.49
ANKLE = 0.09
TOE_HEIGHT = 0.0
TOE_FORWARD = -0.18
LEG_SIDE = 0.1

SHOULDER_HEIGHT = 1.47
CLAVICLE_SIDE = 0.04
SHOULDER_SIDE = 0.18
ELBOW_SIDE = 0.46
WRIST_SIDE = 0.71
HAND_TIP_SIDE = 0.79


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

    return bones


# Позы замаха, в градусах, по локальным осям костей.
#
# Оси у костей Blender считаются от направления самой кости: локальная Y идёт вдоль кости,
# локальная Z при нулевом roll тянется к мировому верху. Отсюда два правила, на которых
# держатся все числа ниже:
#
#   вертикальная кость (позвоночник): вращение по Y — скрутка, по X — наклон вперёд;
#   кость руки в T-позе: вращение по X поднимает руку вверх, по Z ведёт её вперёд-назад.
#
# Кадры: 0 — покой, 6 — замах, 12 — начало удара, 18 — удар, 30 — возврат в покой.
# Именно так и устроена коммитная атака: длинный замах, короткий удар, долгое восстановление.
def pose_table():
    return {
        0: {},
        6: {
            "Spine": (0, 10, 0),
            "Chest": (-5, 12, 0),
            "UpperChest": (-5, 14, 0),
            "Head": (0, -12, 0),
            "RightUpperArm": (75, 0, 20),
            "RightLowerArm": (0, 0, -45),
            "RightHand": (0, 0, -15),
            "LeftUpperArm": (10, 0, -20),
        },
        12: {
            "Spine": (2, 0, 0),
            "Chest": (5, -4, 0),
            "UpperChest": (5, -6, 0),
            "Head": (0, -4, 0),
            "RightUpperArm": (40, 0, -25),
            "RightLowerArm": (0, 0, -20),
            "RightHand": (0, 0, -5),
            "LeftUpperArm": (5, 0, -10),
        },
        18: {
            "Spine": (8, -12, 0),
            "Chest": (10, -16, 0),
            "UpperChest": (8, -18, 0),
            "Head": (6, 10, 0),
            "RightUpperArm": (-25, 0, -60),
            "RightLowerArm": (0, 0, 0),
            "RightHand": (0, 0, 10),
            "LeftUpperArm": (-5, 0, 25),
        },
        30: {},
    }


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    armature = bpy.data.armatures.new(RIG_NAME)
    rig = bpy.data.objects.new(RIG_NAME, armature)

    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    created = {}

    for name, parent, head, tail in bone_table():
        bone = armature.edit_bones.new(name)
        bone.head = Vector(head)
        bone.tail = Vector(tail)
        bone.roll = 0.0

        if parent is not None:
            bone.parent = created[parent]
            bone.use_connect = False

        created[name] = bone

    bpy.ops.object.mode_set(mode="OBJECT")

    return rig, armature


def animate(rig):
    scene = bpy.context.scene
    scene.render.fps = FRAME_RATE
    scene.frame_start = 0
    scene.frame_end = LAST_FRAME

    action = bpy.data.actions.new(ACTION_NAME)
    rig.animation_data_create()
    rig.animation_data.action = action

    poses = pose_table()
    animated = sorted({name for pose in poses.values() for name in pose})

    for bone in rig.pose.bones:
        bone.rotation_mode = "XYZ"

    for frame in sorted(poses):
        scene.frame_set(frame)

        for name in animated:
            angles = poses[frame].get(name, (0, 0, 0))
            bone = rig.pose.bones[name]
            bone.rotation_euler = [math.radians(angle) for angle in angles]
            bone.keyframe_insert(data_path="rotation_euler", frame=frame)

    # Ключ на таз в каждом кадре: без хотя бы одной дорожки на корневой кости экспортёр
    # выкидывает её из бейка, а Unity ждёт корень в клипе — иначе ретаргет теряет опору.
    hips = rig.pose.bones["Hips"]

    for frame in sorted(poses):
        hips.keyframe_insert(data_path="location", frame=frame)
        hips.keyframe_insert(data_path="rotation_euler", frame=frame)

    return action, animated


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


def main():
    path = sys.argv[-1] if sys.argv[-1].endswith(".fbx") else OUTPUT_PATH

    rig, armature = build()
    action, animated = animate(rig)

    print("PROBE BONES:", len(armature.bones))
    print("PROBE ANIMATED:", ",".join(animated))
    print("PROBE FRAMES:", LAST_FRAME + 1, "at", FRAME_RATE, "fps")
    print("PROBE ACTION:", action.name, "keys at", ",".join(str(frame) for frame in sorted(pose_table())))

    export(path)

    print("PROBE EXPORTED:", path)


main()

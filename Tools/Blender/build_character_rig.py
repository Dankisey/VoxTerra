
import math
import sys
import bpy
from mathutils import Vector

OUTPUT_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx"
RIG_NAME = "CharacterRig"


HEIGHT = 2.0
HEAD_TOP = HEIGHT
NECK_TOP = 1.25
NECK_BOTTOM = 1.125
UPPER_CHEST_BOTTOM = 0.875
CHEST_BOTTOM = 0.75
SPINE_BOTTOM = 0.625
PELVIS = 0.5

KNEE = 0.3125
ANKLE = 0.125
TOE_HEIGHT = 0.0625
TOE_FORWARD = -0.21875
LEG_SIDE = 0.15625

SHOULDER_HEIGHT = 1.125
CLAVICLE_SIDE = 0.03125
SHOULDER_SIDE = 0.15625
ELBOW_SIDE = 0.40625
WRIST_SIDE = 0.65625
HAND_TIP_SIDE = 0.8125
WEAPON_SOCKET_SIDE = 0.875

TAIL_ROOT_BACK = 0.1875
TAIL_ROOT_HEIGHT = 0.5625
TAIL_TIP_BACK = 0.4375
TAIL_TIP_HEIGHT = 0.4375
TAIL_MIDDLE_BACK = 0.46875
TAIL_CHAIN_TIP_BACK = 0.78125
TAIL_CHAIN_END_BACK = 1.09375

def bone_table():
    bones = [
        ("Hips", None, (0, 0, PELVIS), (0, 0, SPINE_BOTTOM)),
        ("Spine", "Hips", (0, 0, SPINE_BOTTOM), (0, 0, CHEST_BOTTOM)),
        ("Chest", "Spine", (0, 0, CHEST_BOTTOM), (0, 0, UPPER_CHEST_BOTTOM)),
        ("UpperChest", "Chest", (0, 0, UPPER_CHEST_BOTTOM), (0, 0, NECK_BOTTOM)),
        ("Neck", "UpperChest", (0, 0, NECK_BOTTOM), (0, 0, NECK_TOP)),
        ("Head", "Neck", (0, 0, NECK_TOP), (0, 0, HEAD_TOP)),
        ("Tail", "Hips", (0, TAIL_ROOT_BACK, TAIL_ROOT_HEIGHT), (0, TAIL_TIP_BACK, TAIL_TIP_HEIGHT)),
        ("TailMiddle", "Tail", (0, TAIL_MIDDLE_BACK, TAIL_ROOT_HEIGHT), (0, TAIL_CHAIN_TIP_BACK, TAIL_ROOT_HEIGHT)),
        ("TailTip", "TailMiddle", (0, TAIL_CHAIN_TIP_BACK, TAIL_ROOT_HEIGHT), (0, TAIL_CHAIN_END_BACK, TAIL_ROOT_HEIGHT)),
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


def to_unity_axes(point):
    x, forward, up = point

    return (x, up, -forward)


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
            # Allow procedural effectors to move independently of parent tips.
            bone.use_connect = False

        created[bone_name] = bone

    bpy.ops.object.mode_set(mode="OBJECT")

    # Cancel the exporter axis rotation; bone data is already in Unity axes.
    rig.rotation_euler = (math.radians(90.0), 0.0, 0.0)

    return rig, armature


def export(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        object_types={"ARMATURE"},
        add_leaf_bones=False,   # Prevent the exporter from appending end bones.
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


if __name__ == "__main__":
    main()

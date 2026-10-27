"""Orc parts with the human-like shape A chosen by the user."""

import os

import character_human as human
from character_voxels import *

FOLDER = os.path.join(PARTS_DIR, "Orc")
TUSK = (238, 226, 190)
MOUTH_SHADOW = (44, 43, 28)
ORC_IRIS = gray(254)
EAR_SKIN = gray(252)
HEAD_PIVOT_HALF = (12.0, 0.0, 11.0)
JAW_FRONT = 23
LOWER_JAW_TOP = 4


def normalized_part(name, voxels, detail, pivot, groups):
    shift = tuple(-min(cell[axis] for cell in voxels) for axis in range(3))
    shifted = {tuple(cell[axis] + shift[axis] for axis in range(3)): color for cell, color in voxels.items()}
    shifted_pivot = (pivot[0] + shift[0], pivot[1] + shift[2], pivot[2] + shift[1])
    return Part(name, shifted, PIVOT_CUSTOM, detail=detail, pivot=shifted_pivot, groups=groups)


def head(female):
    """Chosen skull and lower jaw with gender brows; eyes and tusks are separate options."""
    cells = {}

    for x in range(1, 11):
        for y in range(10):
            for z in range(11):
                corner = x in (1, 10) and y in (0, 9)
                crown = z == 10 and (x in (1, 10) or y in (0, 9))
                jaw_cut = z == 0 and (x in (1, 10) or y == 0)
                soft_chin = female and z < 2 and x in (1, 10)

                if not (corner or crown or jaw_cut or soft_chin):
                    cells[(x, y, z)] = LIGHT

    voxels = human.doubled(cells)

    for z in range(1, 7):
        edge = 7 if z == 1 else 6
        front = JAW_FRONT if z <= LOWER_JAW_TOP else 20

        for x in range(edge, 24 - edge):
            for y in range(19, front + 1):
                voxels[(x, y, z)] = LIGHT

    for x in range(10, 14):
        for z in range(7, 10):
            for y in (20, 21):
                voxels[(x, y, z)] = LIGHT

    for x in range(6, 18):
        for y in range(20, JAW_FRONT):
            voxels[(x, y, LOWER_JAW_TOP + 1)] = MOUTH_SHADOW

    for x in (6, 7, 16, 17):
        del voxels[(x, JAW_FRONT - 1, LOWER_JAW_TOP + 1)]

    for left, right in ((6, 9), (14, 17)):
        for x in range(left, right + 1):
            voxels[(x, 20, 15 if female else 14)] = BROW

    return voxels


def ears():
    """The same pointed ears accompany every hairstyle, including bald."""
    voxels = {}

    for side, root in ((-1, 1), (1, 10)):
        for step in range(1, 4):
            for y in range(4, 7):
                for z in range(4 + step, 8):
                    voxels[(root + side * step, y, z)] = EAR_SKIN

    return voxels


def eyes(style, female):
    """Draw one eye, then reflect its shape, colors, and lash together."""
    voxels = {}
    bottom = 9 if style == "Bright" else 10

    for x in range(6, 10):
        top = 11 if style == "Stern" and x >= 8 else 12

        for z in range(bottom, top + 1):
            voxels[(x, 20, z)] = EYE_WHITE

        voxels[(x, 20, top + 1)] = LID

        if x in (7, 8):
            for z in range(bottom, top + 1):
                voxels[(x, 20, z)] = ORC_IRIS

    if female:
        voxels[(5, 20, 12)] = LID
        voxels[(5, 20, 13)] = LID

    voxels.update({(23 - x, y, z): color for (x, y, z), color in list(voxels.items())})

    return voxels


def tusks(style):
    """Both tips curve outward; only the broken option has unequal lengths."""
    voxels = {}

    for side in (-1, 1):
        large = style == "Large" or (style == "Broken" and side == -1)
        height = 6 if large else 4

        if style == "Broken" and side == 1:
            height = 2

        for level in range(1, height):
            z = level + LOWER_JAW_TOP
            width = 2 if level < height - 1 else 1
            root = 5 if large and level >= 4 else 6

            for x in range(root, root + width):
                for y in (JAW_FRONT - 1, JAW_FRONT):
                    voxels[(x if side == -1 else 23 - x, y, z)] = TUSK

    return voxels


def hairstyle(style):
    voxels = {}

    if style == "Mohawk":
        for y in range(0, 10):
            top = 13 if 2 <= y <= 7 else 12

            for x in (5, 6):
                for z in range(10, top + 1):
                    voxels[(x, y, z)] = HAIR_TOP if z == top else HAIR
    elif style == "Topknot":
        voxels = {cell: color for cell, color in human.low_hair_cap().items()
                  if not ((cell[0] <= 1 or cell[0] >= 10) and cell[1] >= 3 and cell[2] < 9)
                  and not (cell[1] >= 10 and cell[2] < 9)}
        human.add_rounded_box(voxels, (4, -3, 8), 4)
        voxels = human.shaded_hair(voxels, lambda x, y, z: x in (5, 6) and y >= 8 and z >= 10)

    voxels.update(ears())
    return voxels


def parts():
    result = []

    for female, gender in ((False, "Male"), (True, "Female")):
        result.append(normalized_part(gender + "Head", head(female), DETAIL_DOUBLE, HEAD_PIVOT_HALF,
                                      {LIGHT: GROUP_SKIN, BROW: GROUP_HAIR}))
        result.append(human.torso_part(gender + "Torso", human.female_torso() if female else human.male_torso()))

        for style in ("Calm", "Bright", "Stern"):
            result.append(normalized_part(gender + "Eyes" + style, eyes(style, female), DETAIL_DOUBLE,
                                          HEAD_PIVOT_HALF, {ORC_IRIS: GROUP_EYES}))

    for style in ("Mohawk", "Topknot", "Bald"):
        result.append(normalized_part("Hair" + style, hairstyle(style), DETAIL_BASE, HEAD_PIVOT,
                                      {EAR_SKIN: GROUP_SKIN, HAIR: GROUP_HAIR, HAIR_TOP: GROUP_HAIR,
                                       HAIR_DARK: GROUP_HAIR}))

    for style in ("Small", "Large", "Broken"):
        result.append(normalized_part("Tusks" + style, tusks(style), DETAIL_DOUBLE, HEAD_PIVOT_HALF, {}))

    return result


if __name__ == "__main__":
    write_parts(FOLDER, parts())

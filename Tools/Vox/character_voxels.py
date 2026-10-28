"""Shared pieces of playable character parts: colors, color groups, skull, hands, feet, and file output.

Race modules (character_<race>.py) draw their own heads, torsos, and options with these helpers;
build_character_parts.py writes every race. Importing this module has no side effects.
"""

import os
import re

import vox_writer

PARTS_DIR = "Assets/_Project/Art/Parts"

PIVOT_BOTTOM_CENTER = 0
PIVOT_CENTER = 1
PIVOT_CUSTOM = 2
DETAIL_BASE = 1
DETAIL_DOUBLE = 2


def gray(value):
    return (value, value, value)


# Grouped voxels are drawn in grays: the game multiplies them by the chosen palette color.
LIGHT = gray(255)
SIDE = gray(228)
SHADE = gray(205)
DEEP = gray(170)
HEM = gray(150)
BELT = gray(72)
BUCKLE = gray(235)
BLUSH = (236, 128, 118)

BOOT = (72, 64, 70)
BOOT_SIDE = (64, 57, 63)
SOLE = (31, 28, 31)

EYE_WHITE = (245, 243, 238)
IRIS = gray(255)
LID = (34, 24, 22)
BROW = gray(133)
MOUTH = (132, 62, 58)
HAIR_TOP = gray(255)
HAIR = gray(226)
HAIR_DARK = gray(187)

# Palette rows mark CharacterColorGroup values for the importer: row = group, 32 colors per row.
GROUP_NONE = 0
GROUP_SKIN = 1
GROUP_HAIR = 2
GROUP_EYES = 3
GROUP_CLOTHING = 4
GROUP_SKIN_LIGHT = 5
GROUP_SKIN_DARK = 6
GROUP_SKIN_HORN = 7
GROUP_ROW_SIZE = 32

SKULL_X = range(1, 11)
SKULL_Y = range(0, 10)
SKULL_Z = range(0, 11)
HEAD_DEPTH = 11
HEAD_PIVOT = (6.0, 0.0, HEAD_DEPTH / 2.0)
HEAD_PIVOT_IN_FILE = (6.0, HEAD_DEPTH / 2.0, 0.0)

FACE_SIZE = (20, 1, 22)
FACE_PIVOT = (10.0, 0.0, 0.0)

TORSO_WIDTH = 9
TORSO_DEPTH = 6
TORSO_HEIGHT = 12
TORSO_BELT = 4


class Part:
    """One part file: voxels in file axes, how the importer builds it, and its color groups."""

    def __init__(self, name, voxels, pivot_mode, detail=DETAIL_BASE, pivot=None, groups=None, size=None):
        self.name = name
        self.voxels = voxels
        self.pivot_mode = pivot_mode
        self.detail = detail
        self.pivot = pivot
        self.groups = groups or {}
        self.size = size


def all_in(group, voxels, except_colors=()):
    return {color: group for color in set(voxels.values()) if color not in except_colors}


def is_skull(x, y, z, jaw_layers=2):
    """Skull cell: a 10 x 10 x 11 box with beveled edges and a jaw narrower than the forehead."""
    is_inside = x in SKULL_X and y in SKULL_Y and z in SKULL_Z

    if is_inside is False:
        return False

    top = SKULL_Z[-1]
    is_side = x in (SKULL_X[0], SKULL_X[-1])
    is_back = y == SKULL_Y[0]
    is_front = y == SKULL_Y[-1]

    if is_side and (is_back or is_front):
        return False

    if z == top and (is_side or is_back or is_front):
        return False

    if z < jaw_layers and is_side:
        return False

    if z == 0 and is_back:
        return False

    return True


def skull_cells(jaw_layers=2):
    return [(x, y, z) for x in SKULL_X for y in SKULL_Y for z in SKULL_Z if is_skull(x, y, z, jaw_layers)]


def shell_around(cells, keep, reach_of, bounds):
    """Cells within reach_of(cell) of any given cell, outside the given cells, where keep(cell) allows."""
    occupied = set(cells)
    shell = set()
    (min_x, max_x), (min_y, max_y), (min_z, max_z) = bounds

    for x in range(min_x, max_x):
        for y in range(min_y, max_y):
            for z in range(min_z, max_z):
                if (x, y, z) in occupied or keep(x, y, z) is False:
                    continue

                reach = reach_of(x, y, z)
                is_near = any(
                    (x - cx) ** 2 + (y - cy) ** 2 + (z - cz) ** 2 <= reach * reach
                    for cx, cy, cz in cells
                )

                if is_near:
                    shell.add((x, y, z))

    return shell


def head_attachment(voxels):
    """Shift an attachment drawn in head coordinates to start at zero, keeping its pivot on the head pivot."""
    shift = tuple(-min(cell[axis] for cell in voxels) for axis in range(3))
    shifted = {(x + shift[0], y + shift[1], z + shift[2]): color for (x, y, z), color in voxels.items()}
    pivot_unity = (
        HEAD_PIVOT_IN_FILE[0] + shift[0],
        HEAD_PIVOT_IN_FILE[2] + shift[2],
        HEAD_PIVOT_IN_FILE[1] + shift[1],
    )

    return shifted, pivot_unity


def hand():
    voxels = {}

    for x in range(4):
        for y in range(4):
            for z in range(4):
                if z == 0:
                    shade = SHADE
                elif y == 3 and z == 1:
                    shade = SIDE
                else:
                    shade = LIGHT

                voxels[(x, y, z)] = shade

    return voxels


def boot():
    voxels = {}

    for x in range(4):
        for y in range(6):
            voxels[(x, y, 0)] = SOLE
            voxels[(x, y, 1)] = BOOT_SIDE if y == 0 else BOOT

    return voxels


def hands_and_feet():
    hand_voxels = hand()
    boot_voxels = boot()

    return [
        Part("HandLeft", hand_voxels, PIVOT_CENTER, groups=all_in(GROUP_SKIN, hand_voxels)),
        Part("HandRight", hand_voxels, PIVOT_CENTER, groups=all_in(GROUP_SKIN, hand_voxels)),
        Part("FootLeft", boot_voxels, PIVOT_CUSTOM, pivot=(2.0, 2.0, 2.0)),
        Part("FootRight", boot_voxels, PIVOT_CUSTOM, pivot=(2.0, 2.0, 2.0)),
    ]


def write_vox(path, voxels, size=None, groups=None):
    """voxels: (x, y, z) -> RGB color in file axes; groups: color -> color group, missing colors get none."""
    groups = groups or {}
    index_of = {}
    used_in_row = {}

    for color in sorted(set(voxels.values())):
        group = groups.get(color, GROUP_NONE)
        place = used_in_row.get(group, 0)

        if place >= GROUP_ROW_SIZE:
            raise ValueError("more than %d colors in color group %d" % (GROUP_ROW_SIZE, group))

        index_of[color] = group * GROUP_ROW_SIZE + place + 1
        used_in_row[group] = place + 1

    if size is None:
        size = vox_writer.size_of(voxels)

    records = [(x, y, z, index_of[color]) for (x, y, z), color in sorted(voxels.items())]
    palette = vox_writer.palette_with({index: color + (255,) for color, index in index_of.items()})
    vox_writer.write_vox(path, size, records, palette)

    return size


def write_meta(path, pivot_mode, detail, pivot_unity):
    meta_path = path + ".meta"

    if os.path.isfile(meta_path) is False:
        print("  no .meta for %s yet: let Unity import it and run the script again" % path)
        return

    with open(meta_path, encoding="utf-8") as file:
        text = file.read()

    if "_detail:" in text:
        text = re.sub(r"_detail: \d+", "_detail: %d" % detail, text)
    else:
        text = text.replace("  _pivot:", "  _detail: %d\n  _pivot:" % detail, 1)

    text = re.sub(r"_pivot: \d+", "_pivot: %d" % pivot_mode, text)

    if pivot_unity is not None:
        x, y, z = pivot_unity
        text = re.sub(r"_customPivotVoxels: \{[^}]*\}", "_customPivotVoxels: {x: %g, y: %g, z: %g}" % (x, y, z), text)

    if "_hasColorGroups:" in text:
        text = re.sub(r"_hasColorGroups: \d+", "_hasColorGroups: 1", text)
    else:
        text = text.rstrip("\n") + "\n  _hasColorGroups: 1\n"

    with open(meta_path, "w", encoding="utf-8", newline="") as file:
        file.write(text)


def write_parts(folder, parts, write_metadata=True):
    if os.path.isdir(folder) is False:
        os.makedirs(folder)

    for part in parts:
        path = os.path.join(folder, part.name + ".vox")
        written = write_vox(path, part.voxels, part.size, part.groups)
        if write_metadata:
            write_meta(path, part.pivot_mode, part.detail, part.pivot)

        print("PART %s size=%s voxels=%d" % (path, written, len(part.voxels)))

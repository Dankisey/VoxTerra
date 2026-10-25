
import os
import re

import vox_writer

OUTPUT_DIR = "Assets/_Project/Art/Parts"

PIVOT_BOTTOM_CENTER = 0
PIVOT_CUSTOM = 2
DETAIL_BASE = 1
DETAIL_DOUBLE = 2


def gray(value):
    return (value, value, value)


LIGHT = gray(255)
SIDE = gray(228)
SHADE = gray(205)
DEEP = gray(170)
HEM = gray(150)
BELT = gray(72)
BUCKLE = gray(235)
BLUSH = (255, 200, 196)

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
GROUP_ROW_SIZE = 32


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



SKULL_X = range(1, 11)
SKULL_Y = range(0, 10)
SKULL_Z = range(0, 11)
HEAD_DEPTH = 11


def is_skull(x, y, z):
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

    if z <= 1 and is_side:
        return False

    if z == 0 and is_back:
        return False

    return True


def head():
    voxels = {}

    for x in SKULL_X:
        for y in SKULL_Y:
            for z in SKULL_Z:
                if is_skull(x, y, z) is False:
                    continue

                is_bevel = x in (2, 9) and y in (SKULL_Y[0], SKULL_Y[-1])
                is_side = x in (SKULL_X[0], SKULL_X[-1]) or y == SKULL_Y[0] or is_bevel

                if z <= 1:
                    shade = SHADE
                elif is_side:
                    shade = SIDE
                else:
                    shade = LIGHT

                voxels[(x, y, z)] = shade

    for x in (2, 9):
        voxels[(x, 9, 3)] = BLUSH

    for x in (5, 6):
        voxels[(x, 10, 4)] = LIGHT
        voxels[(x, 10, 3)] = SIDE

    for ear_x in (0, 11):
        for y in (4, 5):
            for z in (3, 4, 5):
                voxels[(ear_x, y, z)] = SHADE if y == 5 and z == 4 else SIDE

    return voxels, None


def face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((4, 15), (5, 14)):
        for z in (9, 10, 11):
            put(left_x, z, IRIS)
            put(right_x, z, IRIS)

    for left_x, right_x in ((3, 16), (4, 15), (5, 14)):
        put(left_x, 12, LID)
        put(right_x, 12, LID)

    put(4, 11, EYE_WHITE)
    put(14, 11, EYE_WHITE)

    for x in range(3, 7):
        put(x, 14, BROW)
        put(19 - x, 14, BROW)

    for x in range(8, 12):
        put(x, 3, MOUTH)

    return voxels, (20, 1, 22), (10.0, 0.0, 0.0)


def is_above_hairline(x, y, z):
    """Hair grows above the forehead and ears, and lower at the back of the head."""
    is_front = y >= SKULL_Y[-1]
    is_face_side_lock = x <= SKULL_X[0] or x >= SKULL_X[-1]

    if is_front:
        return z >= (5 if is_face_side_lock else 9)

    if y <= 1:
        return z >= (3 if x % 3 == 1 else 2)

    return z >= 6


def hair_thickness(x, y, z):
    """Hair reach from the skull: close at the neck, fuller toward the crown, domed on top."""
    if z >= SKULL_Z[-1]:
        crown = 1.0 - ((x - 5.5) / 6.5) ** 2 - ((y - 4.0) / 6.5) ** 2
        return 1.7 + 1.3 * max(crown, 0.0)

    return 1.0 + 0.2 * max(z - 6, 0)


def hair():
    skull = [(x, y, z) for x in SKULL_X for y in SKULL_Y for z in SKULL_Z if is_skull(x, y, z)]
    head_cells, _ = head()
    voxels = {}

    for x in range(-3, 15):
        for y in range(-3, 12):
            for z in range(0, 17):
                if (x, y, z) in head_cells or is_above_hairline(x, y, z) is False:
                    continue

                reach = hair_thickness(x, y, z)
                is_near_skull = any(
                    (x - sx) ** 2 + (y - sy) ** 2 + (z - sz) ** 2 <= reach * reach
                    for sx, sy, sz in skull
                )

                if is_near_skull:
                    voxels[(x, y, z)] = HAIR

    for x, bottom in zip(range(2, 10), (9, 8, 9, 8, 8, 9, 8, 9)):
        for z in range(bottom, 11):
            voxels[(x, 10, z)] = HAIR

    for x, y in ((4, 7), (7, 5), (5, 2)):
        column_top = max(z for (cx, cy, z) in voxels if cx == x and cy == y)
        voxels[(x, y, column_top + 1)] = HAIR_TOP
        voxels[(x, y - 1, column_top + 1)] = HAIR_TOP

    shaded = {}

    for (x, y, z), color in voxels.items():
        is_hem = (x, y, z - 1) not in voxels and is_above_hairline(x, y, z - 1) is False
        is_fringe_tip = y == 10 and (x, y, z - 1) not in voxels
        is_strand = (x % 3 == 0 and y <= 1) or (y % 3 == 0 and (x <= 0 or x >= 11))

        if is_hem or is_fringe_tip or (is_strand and z <= 9):
            shade = HAIR_DARK
        elif color == HAIR_TOP or z >= 11:
            shade = HAIR_TOP
        else:
            shade = HAIR

        shaded[(x, y, z)] = shade

    # Move the pivot with the file-coordinate shift to preserve its attachment point.
    shift = tuple(-min(cell[axis] for cell in shaded) for axis in range(3))
    shifted = {(x + shift[0], y + shift[1], z + shift[2]): color for (x, y, z), color in shaded.items()}
    head_pivot_in_file = (6.0, HEAD_DEPTH / 2.0, 0.0)
    pivot_unity = (head_pivot_in_file[0] + shift[0], head_pivot_in_file[2] + shift[2], head_pivot_in_file[1] + shift[1])

    return shifted, pivot_unity




def torso():
    width, depth, height = 9, 6, 12
    voxels = {}
    belt = 4

    for x in range(width):
        for y in range(depth):
            for z in range(height):
                is_vertical_edge = x in (0, width - 1) and y in (0, depth - 1)

                if is_vertical_edge:
                    continue

                is_side = x in (0, width - 1) or y == 0

                if z == belt:
                    shade = BELT
                elif z == 0:
                    shade = HEM
                elif z < belt:
                    shade = DEEP if is_side else SHADE
                else:
                    shade = SIDE if is_side else LIGHT

                voxels[(x, y, z)] = shade

    front = depth - 1
    voxels[(4, front, belt)] = BUCKLE

    for x in range(2, 7):
        voxels[(x, front, height - 1)] = DEEP

    for x in range(3, 6):
        voxels[(x, front, height - 2)] = SHADE

    return voxels, None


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

    return voxels, None


def foot():
    voxels = {}

    for x in range(4):
        for y in range(6):
            voxels[(x, y, 0)] = SOLE
            voxels[(x, y, 1)] = BOOT_SIDE if y == 0 else BOOT

    return voxels, None




def all_in(group, voxels, except_colors=()):
    return {color: group for color in set(voxels.values()) if color not in except_colors}


def write_meta(name, pivot_mode, detail, pivot_unity):
    path = os.path.join(OUTPUT_DIR, name + ".vox.meta")

    if os.path.isfile(path) is False:
        print("  no .meta for %s yet: let Unity import it and run the script again" % name)
        return

    with open(path, encoding="utf-8") as file:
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

    with open(path, "w", encoding="utf-8", newline="") as file:
        file.write(text)


def main():
    head_voxels, _ = head()
    hair_voxels, hair_pivot = hair()
    face_voxels, face_size, face_pivot = face()
    torso_voxels, _ = torso()
    hand_voxels, _ = hand()
    foot_voxels, _ = foot()

    head_pivot = (6.0, 0.0, HEAD_DEPTH / 2.0)

    face_groups = {IRIS: GROUP_EYES, BROW: GROUP_HAIR}

    parts = [
        ("Head", head_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, head_pivot, all_in(GROUP_SKIN, head_voxels)),
        ("Hair", hair_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, hair_pivot, all_in(GROUP_HAIR, hair_voxels)),
        ("Face", face_voxels, face_size, PIVOT_CUSTOM, DETAIL_DOUBLE, face_pivot, face_groups),
        ("Torso", torso_voxels, None, PIVOT_BOTTOM_CENTER, DETAIL_BASE, None, all_in(GROUP_CLOTHING, torso_voxels, (BELT, BUCKLE))),
        ("HandLeft", hand_voxels, None, 1, DETAIL_BASE, None, all_in(GROUP_SKIN, hand_voxels)),
        ("HandRight", hand_voxels, None, 1, DETAIL_BASE, None, all_in(GROUP_SKIN, hand_voxels)),
        ("FootLeft", foot_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, (2.0, 2.0, 2.0), {}),
        ("FootRight", foot_voxels, None, PIVOT_CUSTOM, DETAIL_BASE, (2.0, 2.0, 2.0), {}),
    ]

    for name, voxels, size, pivot_mode, detail, pivot, groups in parts:
        written = write_vox(os.path.join(OUTPUT_DIR, name + ".vox"), voxels, size, groups)
        write_meta(name, pivot_mode, detail, pivot)

        print("PART %s size=%s voxels=%d" % (name, written, len(voxels)))


if __name__ == "__main__":
    main()

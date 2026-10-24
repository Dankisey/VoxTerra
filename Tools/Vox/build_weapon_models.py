
import os

import vox_writer

VOXEL = 0.03125
OUTPUT_DIR = "Assets/_Project/Art/Weapons"

PALETTE = {
    1: (205, 210, 220, 255),
    2: (38, 38, 46, 255),
    3: (150, 105, 62, 255),
    4: (112, 78, 46, 255),
    5: (198, 160, 72, 255),
    6: (96, 68, 44, 255),
    7: (66, 46, 31, 255),
    8: (176, 136, 90, 255),
}

STEEL = 1
DARK = 2
WOOD = 3
LEATHER = 4
BRASS = 5
BARK = 6
BARK_GROOVE = 7
CUT_WOOD = 8


def write_vox(path, size, voxels):
    vox_writer.write_vox(path, size, voxels, vox_writer.palette_with(PALETTE))

    return len(voxels)


def fill(voxels, x_range, y_range, z_range, color):
    for x in x_range:
        for y in y_range:
            for z in z_range:
                voxels[(x, y, z)] = color


def katana():
    voxels = {}

    fill(voxels, range(1, 3), range(1, 4), range(0, 16), DARK)
    fill(voxels, range(0, 4), range(0, 5), range(16, 17), BRASS)
    fill(voxels, range(1, 2), range(1, 4), range(17, 59), STEEL)
    fill(voxels, range(2, 3), range(1, 4), range(17, 58), STEEL)

    return (4, 5, 59), voxels


def sheath():
    voxels = {}

    fill(voxels, range(0, 3), range(0, 5), range(0, 45), DARK)
    fill(voxels, range(0, 3), range(0, 5), range(44, 45), BRASS)
    fill(voxels, range(0, 3), range(0, 5), range(0, 1), BRASS)

    return (3, 5, 45), voxels


def bow():
    height = 48
    depth = 5
    voxels = {}
    middle = (height - 1) * 0.5

    for z in range(height):
        share = (z - middle) / middle
        offset = int(round((depth - 1) * (1.0 - share * share)))
        color = LEATHER if abs(z - middle) < 3.5 else WOOD

        fill(voxels, range(0, 2), range(offset, offset + 1), range(z, z + 1), color)

    return (2, depth, height), voxels


def quiver():
    voxels = {}

    fill(voxels, range(0, 5), range(0, 5), range(0, 17), LEATHER)
    fill(voxels, range(0, 5), range(0, 5), range(16, 17), DARK)
    fill(voxels, range(0, 5), range(0, 5), range(0, 1), DARK)

    for x, y in ((1, 1), (3, 1), (2, 3)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(17, 21), WOOD)
        fill(voxels, range(x, x + 1), range(y, y + 1), range(20, 23), DARK)

    return (5, 5, 23), voxels


def arrow():
    voxels = {}

    fill(voxels, range(3, 5), range(3, 5), range(0, 46), WOOD)
    fill(voxels, range(3, 5), range(3, 5), range(0, 2), DARK)
    fill(voxels, range(3, 5), range(3, 5), range(44, 46), STEEL)

    for z in range(3, 15):
        reach = 3 if z < 10 else 3 - (z - 9) // 2
        fill(voxels, range(3 - reach, 3), range(3, 5), range(z, z + 1), DARK)
        fill(voxels, range(5, 5 + reach), range(3, 5), range(z, z + 1), DARK)
        fill(voxels, range(3, 5), range(3 - reach, 3), range(z, z + 1), DARK)
        fill(voxels, range(3, 5), range(5, 5 + reach), range(z, z + 1), DARK)

    for z, half_width in zip(range(46, 52), (3, 3, 2, 2, 1, 1)):
        fill(voxels, range(4 - half_width, 4 + half_width), range(3, 5), range(z, z + 1), STEEL)

    return (8, 8, 52), voxels


def dagger():
    voxels = {}

    fill(voxels, range(1, 2), range(1, 4), range(0, 4), DARK)
    fill(voxels, range(0, 3), range(0, 5), range(4, 5), BRASS)
    fill(voxels, range(1, 2), range(1, 4), range(5, 12), STEEL)
    fill(voxels, range(1, 2), range(2, 3), range(12, 14), STEEL)

    return (3, 5, 14), voxels


def trap():
    voxels = {}

    fill(voxels, range(1, 7), range(1, 7), range(1, 3), DARK)
    fill(voxels, range(2, 6), range(2, 6), range(0, 1), LEATHER)
    fill(voxels, range(2, 6), range(2, 6), range(3, 4), BRASS)

    for x, y in ((0, 3), (0, 4), (7, 3), (7, 4)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(1, 3), STEEL)

    for x, y in ((3, 0), (4, 0), (3, 7), (4, 7)):
        fill(voxels, range(x, x + 1), range(y, y + 1), range(1, 3), STEEL)

    return (8, 8, 4), voxels


def club():
    length = 72
    width = 12
    handle_side = 6
    handle_length = 21
    step_length = 7
    voxels = {}

    for z in range(length):
        side = handle_side if z < handle_length else min(width, handle_side + (z - handle_length) // step_length + 1)
        low = (width - side) // 2

        for x in range(low, low + side):
            for y in range(low, low + side):
                corner = (x in (low, low + side - 1)) and (y in (low, low + side - 1))

                if corner and side > handle_side:
                    continue

                groove = (x + y * 3 + z) % 5 == 0
                voxels[(x, y, z)] = BARK_GROOVE if groove else BARK

    for (x, y, z), color in list(voxels.items()):
        if z == length - 1:
            voxels[(x, y, z)] = CUT_WOOD

    for x, y, z in ((width, 4, 36), (-1, 6, 46), (4, width, 57), (6, -1, 64)):
        voxels[(x, y, z)] = CUT_WOOD

    shifted = {(x + 1, y + 1, z): color for (x, y, z), color in voxels.items()}

    return (width + 2, width + 2, length), shifted


def spear():
    shaft_length = 58
    head_length = 14
    width = 6
    shaft_low = 2
    voxels = {}

    for z in range(shaft_length):
        bend = 1 if 20 <= z < 38 else 0
        wrapped = 14 <= z < 18 or 34 <= z < 38

        for x in range(shaft_low, shaft_low + 2):
            for y in range(shaft_low + bend, shaft_low + bend + 2):
                voxels[(x, y, z)] = LEATHER if wrapped else WOOD

    for z in range(shaft_length - 4, shaft_length):
        fill(voxels, range(shaft_low - 1, shaft_low + 3), range(shaft_low - 1, shaft_low + 3), range(z, z + 1), DARK)

    for step in range(head_length):
        z = shaft_length + step
        half = 0 if step >= head_length - 3 else (1 if step >= head_length - 7 else 2)
        tilt = 1 if step >= head_length - 5 else 0

        for x in range(shaft_low - half + tilt, shaft_low + 2 + half + tilt):
            fill(voxels, range(x, x + 1), range(shaft_low, shaft_low + 2), range(z, z + 1), STEEL)

    return (width, width, shaft_length + head_length), voxels


FINE_VOXEL = 0.015625

MODELS = {
    "Katana": (katana, VOXEL),
    "Sheath": (sheath, VOXEL),
    "Bow": (bow, VOXEL),
    "Quiver": (quiver, VOXEL),
    "Arrow": (arrow, FINE_VOXEL),
    "Dagger": (dagger, VOXEL),
    "Trap": (trap, VOXEL),
    "Club": (club, VOXEL),
    "Spear": (spear, VOXEL),
}


def main():
    if os.path.isdir(OUTPUT_DIR) is False:
        os.makedirs(OUTPUT_DIR)

    for name, (builder, voxel) in MODELS.items():
        size, voxels = builder()
        path = os.path.join(OUTPUT_DIR, name + ".vox")
        packed = [(x, y, z, color) for (x, y, z), color in sorted(voxels.items())]
        count = write_vox(path, size, packed)

        print("WEAPON %s size=%s voxels=%d meters=%.4f x %.4f x %.4f"
              % (name, size, count, size[0] * voxel, size[2] * voxel, size[1] * voxel))


if __name__ == "__main__":
    main()

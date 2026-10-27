"""Human parts: heads, eyes, and torsos per gender, hairstyles, beards, and blush. Drawn in grays for color groups."""

import os

from character_voxels import *

FOLDER = os.path.join(PARTS_DIR, "Human")


JAW_STEPS = 2
FACE_Y = SKULL_Y[-1] * 2 + 1
NOSE_ROWS = {6: (11, 12), 7: (10, 11, 12, 13), 8: (11, 12)}
MOUTH_CELLS = [(x, 3) for x in range(10, 14)]
MALE_BROWS = [(x, 14) for x in list(range(5, 9)) + list(range(15, 19))]
FEMALE_BROWS = [(x, 14) for x in list(range(5, 8)) + list(range(16, 19))] + [(4, 13), (19, 13)]
BLUSH_CELLS = [(x, z) for x in (5, 6, 17, 18) for z in (6, 7)]
MALE_SHOULDER_LAYERS = range(TORSO_HEIGHT - 4, TORSO_HEIGHT - 1)
BUST_ROWS = {7: (1, 7), 8: (1, 7), 9: (2, 6)}
HIP_LAYERS = range(0, TORSO_BELT)
HIP_COLUMNS = range(2, 7)
LOW_HAIRLINE_Z = 8
TEMPLE_Z = 5
NAPE_Z = 2
SHORT_NAPE_Z = 4
JAW_LOCK_Z = 2
CHEEK_LOCK_Z = 4
SWEPT_FRINGE_BOTTOMS = (9, 9, 8, 8, 8, 7, 7, 6)
CURTAIN_FRINGE_BOTTOMS = (6, 7, 8, 9, 9, 8, 7, 6)
BUN_CORNER = (3, -6, 8)
BUN_SIZE = 6
BOB_BANG_BOTTOMS = (7, 8, 8, 7, 7, 8, 8, 7)
BOB_BOTTOM_Z = 1
PONYTAIL_ROOT = (5, 6)
PONYTAIL_FULL = (4, 5, 6, 7)
LONG_SIDE_BOTTOMS = {1: -3, 2: -3, 3: -2, 4: -1, 5: -1}
LONG_BACK_BOTTOMS = {0: -3, 1: -3, 2: -4, 3: -4, 4: -5, 5: -5, 6: -5, 7: -5, 8: -4, 9: -4, 10: -3, 11: -3}


def skull():
    """The head in body voxels: one skin tone, a flat face, jaw corners cut in steps, ears on the sides."""
    voxels = {}

    for x in SKULL_X:
        for y in SKULL_Y:
            for z in SKULL_Z:
                cut = JAW_STEPS - z
                is_jaw_corner = cut > 0 and (x < SKULL_X[0] + cut or x > SKULL_X[-1] - cut)

                if is_skull(x, y, z, jaw_layers=0) and is_jaw_corner is False:
                    voxels[(x, y, z)] = LIGHT

    for ear_x in (0, 11):
        for y in (4, 5):
            for z in (3, 4, 5):
                voxels[(ear_x, y, z)] = LIGHT

    return voxels


def doubled(voxels):
    return {(x * 2 + dx, y * 2 + dy, z * 2 + dz): color
            for (x, y, z), color in voxels.items() for dx in (0, 1) for dy in (0, 1) for dz in (0, 1)}


def head(brows):
    """The shared head at half voxels: a round nose two voxels out, a short mouth, and the gender's brows."""
    voxels = doubled(skull())

    for z, columns in NOSE_ROWS.items():
        for x in columns:
            voxels[(x, FACE_Y + 1, z)] = LIGHT
            voxels[(x, FACE_Y + 2, z)] = LIGHT

    for x, z in MOUTH_CELLS:
        voxels[(x, FACE_Y, z)] = MOUTH

    for x, z in brows:
        voxels[(x, FACE_Y, z)] = BROW

    return voxels


def blush():
    """Cheek blush on the face surface, under the outer eye corners."""
    voxels = {(x, FACE_Y, z): BLUSH for x, z in BLUSH_CELLS}

    return half_voxel_attachment(voxels)


def half_voxel_attachment(voxels):
    shift = tuple(-min(cell[axis] for cell in voxels) for axis in range(3))
    shifted = {(x + shift[0], y + shift[1], z + shift[2]): color for (x, y, z), color in voxels.items()}
    pivot = (HEAD_PIVOT_IN_FILE[0] * 2 + shift[0], HEAD_PIVOT_IN_FILE[2] * 2 + shift[2], HEAD_PIVOT_IN_FILE[1] * 2 + shift[1])

    return shifted, pivot


def calm_face():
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

    return voxels


def torso(width_at):
    """A clothed torso: each layer spans the columns width_at(z) gives, with cut vertical edges, a belt, and a collar."""
    voxels = {}

    for z in range(TORSO_HEIGHT):
        left, right = width_at(z)

        for x in range(left, right + 1):
            for y in range(TORSO_DEPTH):
                is_vertical_edge = x in (left, right) and y in (0, TORSO_DEPTH - 1)

                if is_vertical_edge:
                    continue

                is_side = x in (left, right) or y == 0

                if z == TORSO_BELT:
                    shade = BELT
                elif z == 0:
                    shade = HEM
                elif z < TORSO_BELT:
                    shade = DEEP if is_side else SHADE
                else:
                    shade = SIDE if is_side else LIGHT

                voxels[(x, y, z)] = shade

    front = TORSO_DEPTH - 1
    voxels[(4, front, TORSO_BELT)] = BUCKLE

    for x in range(2, 7):
        voxels[(x, front, TORSO_HEIGHT - 1)] = DEEP

    for x in range(3, 6):
        voxels[(x, front, TORSO_HEIGHT - 2)] = SHADE

    return voxels


def male_width(z):
    """Sloped shoulders: three layers one voxel wider on each side, under a top layer of normal width."""
    if z in MALE_SHOULDER_LAYERS:
        return -1, TORSO_WIDTH

    return 0, TORSO_WIDTH - 1


def male_torso():
    voxels = torso(male_width)
    shoulder_bottom = MALE_SHOULDER_LAYERS[0]

    for x, y, z in voxels:
        is_shoulder_underside = z == shoulder_bottom and x in (-1, TORSO_WIDTH)

        if is_shoulder_underside:
            voxels[(x, y, z)] = DEEP

    return {(x + 1, y, z): color for (x, y, z), color in voxels.items()}


def female_width(z):
    """Hourglass: narrow shoulders, belt, and waist, full width at the chest and hips."""
    is_shoulder = z >= TORSO_HEIGHT - 2
    is_waist = TORSO_BELT <= z <= TORSO_BELT + 2

    if is_shoulder or is_waist:
        return 1, TORSO_WIDTH - 2

    return 0, TORSO_WIDTH - 1


def female_torso():
    """The hourglass torso with a bust one voxel in front over a shaded layer just as wide, and hips one voxel fuller front and back."""
    voxels = torso(female_width)
    bust_y = TORSO_DEPTH

    for z, (left, right) in BUST_ROWS.items():
        for x in range(left, right + 1):
            voxels[(x, bust_y, z)] = LIGHT

    bust_bottom = min(BUST_ROWS)
    left, right = BUST_ROWS[bust_bottom]

    for x in range(left, right + 1):
        voxels[(x, bust_y, bust_bottom)] = SIDE
        voxels[(x, bust_y - 1, bust_bottom - 1)] = SHADE

    for z in HIP_LAYERS:
        for x in HIP_COLUMNS:
            voxels[(x, -1, z)] = HEM if z == 0 else DEEP
            voxels[(x, bust_y, z)] = HEM if z == 0 else SHADE

    return {(x, y + 1, z): color for (x, y, z), color in voxels.items()}


def shaded_hair(voxels, is_strand):
    shaded = {}

    for (x, y, z), color in voxels.items():
        if color != HAIR:
            shaded[(x, y, z)] = color
        elif is_strand(x, y, z) or (x, y, z - 1) not in voxels:
            shaded[(x, y, z)] = HAIR_DARK
        elif z >= 11 or (x, y, z + 1) not in voxels:
            shaded[(x, y, z)] = HAIR_TOP
        else:
            shaded[(x, y, z)] = HAIR

    return shaded


def long_hair():
    """A cascade: side hair behind the ears steps longer toward the back, the back falls in clumps, fuller in the middle."""
    voxels = low_hair_cap()
    add_face_locks(voxels, JAW_LOCK_Z)
    head_cells = skull()

    def put(x, y, z):
        if (x, y, z) not in head_cells:
            voxels[(x, y, z)] = HAIR

    for side_x, inner_x in ((SKULL_X[0] - 2, SKULL_X[0] - 1), (SKULL_X[-1] + 2, SKULL_X[-1] + 1)):
        for y, bottom in LONG_SIDE_BOTTOMS.items():
            for z in range(bottom, 9):
                put(side_x, y, z)

                if z < TEMPLE_Z + 1:
                    put(inner_x, y, z)

    for x, bottom in LONG_BACK_BOTTOMS.items():
        for z in range(bottom, 9):
            put(x, -1, z)
            put(x, 0, z)

    for x in PONYTAIL_FULL:
        for z in range(LONG_BACK_BOTTOMS[x] + 1, 7):
            voxels[(x, -2, z)] = HAIR

    def is_strand(x, y, z):
        is_part = x in PONYTAIL_ROOT and y >= 7 and z >= SKULL_Z[-1]
        is_back_gap = y <= 0 and x in (3, 8)
        is_side_gap = x in (SKULL_X[0] - 2, SKULL_X[-1] + 2) and y == 2

        return is_part or (z <= 4 and (is_back_gap or is_side_gap))

    return head_attachment(shaded_hair(voxels, is_strand))


def is_above_low_hairline(x, y, z):
    """Hair starts just above the brows, at the temples, and low on the nape."""
    is_front = y >= SKULL_Y[-1]
    is_side = x <= SKULL_X[0] or x >= SKULL_X[-1]

    if is_front:
        return z >= LOW_HAIRLINE_Z

    if is_side:
        return z >= (TEMPLE_Z + 1 if y >= 6 else TEMPLE_Z)

    if y <= 1:
        return z >= NAPE_Z

    return z >= TEMPLE_Z


def low_hair_reach(x, y, z):
    """Close to the skull on the sides, domed on top."""
    if z >= SKULL_Z[-1]:
        crown = 1.0 - ((x - 5.5) / 6.0) ** 2 - ((y - 4.5) / 6.0) ** 2
        return 1.0 + 2.0 * max(crown, 0.0)

    return 1.0


def low_hair_cap():
    """A domed cap over the skull down to the low hairline, with the forehead corners rounded off."""
    head_cells = skull()
    cells = shell_around(
        skull_cells(),
        lambda x, y, z: (x, y, z) not in head_cells and is_above_low_hairline(x, y, z),
        low_hair_reach,
        ((-3, 15), (-3, 12), (0, 17))
    )
    voxels = {cell: HAIR for cell in cells}

    for x in (SKULL_X[1], SKULL_X[-2]):
        del voxels[(x, SKULL_Y[-1] + 1, LOW_HAIRLINE_Z)]

    return voxels


def add_face_locks(voxels, bottom):
    """Two locks from the part straight down to the bottom height, in front of the ears."""
    for side_x, corner_x in ((SKULL_X[0] - 1, SKULL_X[0]), (SKULL_X[-1] + 1, SKULL_X[-1])):
        for z in range(bottom, 9):
            voxels[(corner_x, SKULL_Y[-1], z)] = HAIR

        for z in range(bottom + 1, 9):
            voxels[(side_x, 8, z)] = HAIR
            voxels[(side_x, 9, z)] = HAIR


def is_above_ears(x, y, z):
    """Short sides stop above the ears and step up toward the nape."""
    is_side = x <= SKULL_X[0] or x >= SKULL_X[-1]

    if is_side and 2 <= y <= 7:
        return z >= TEMPLE_Z + 1

    if y <= 0:
        return z >= SHORT_NAPE_Z

    return True


def short_hair():
    """A side part with one big fringe falling across the forehead to a point at the far temple, and locks to the cheeks."""
    voxels = {cell: color for cell, color in low_hair_cap().items() if is_above_ears(*cell)}

    for x, bottom in zip(range(2, 10), SWEPT_FRINGE_BOTTOMS):
        for z in range(bottom, SKULL_Z[-1] + 1):
            voxels[(x, SKULL_Y[-1] + 1, z)] = HAIR

    add_face_locks(voxels, CHEEK_LOCK_Z)

    def is_strand(x, y, z):
        is_part = x == 3 and y >= 5 and z >= SKULL_Z[-1]
        is_fringe_gap = y == SKULL_Y[-1] + 1 and x in (5, 8) and z <= 8

        return is_part or is_fringe_gap

    return head_attachment(shaded_hair(voxels, is_strand))


def ponytail():
    """A center part, hair swept back to a tie high on the crown, and a tail that hugs the head down to the shoulders."""
    voxels = low_hair_cap()
    add_face_locks(voxels, JAW_LOCK_Z)
    tie_z = max(z for (x, y, z) in voxels if y == 0 and x in PONYTAIL_ROOT)

    for x in PONYTAIL_ROOT:
        voxels[(x, -1, tie_z)] = BELT
        voxels[(x, -1, tie_z - 1)] = BELT

    for z in range(-5, tie_z + 1):
        if z >= tie_z - 1:
            rows, columns = (-2,), PONYTAIL_ROOT
        elif z >= 1:
            rows, columns = (-2, -3), PONYTAIL_FULL
        elif z >= -3:
            rows, columns = (-1, -2), PONYTAIL_FULL
        else:
            rows, columns = (-1, -2), PONYTAIL_ROOT

        for y in rows:
            for x in columns:
                voxels[(x, y, z)] = HAIR

    def is_strand(x, y, z):
        is_part = x in PONYTAIL_ROOT and y >= 7 and z >= SKULL_Z[-1]
        is_tail_edge = y <= -2 and x in (PONYTAIL_FULL[0], PONYTAIL_FULL[-1]) and z <= 3

        return is_part or is_tail_edge

    return head_attachment(shaded_hair(voxels, is_strand))


def add_rounded_box(voxels, corner, size):
    """A cube of hair with its edges and corners cut off, so it reads round."""
    for dx in range(size):
        for dy in range(size):
            for dz in range(size):
                edge_count = sum(1 for offset in (dx, dy, dz) if offset in (0, size - 1))

                if edge_count < 2:
                    voxels[(corner[0] + dx, corner[1] + dy, corner[2] + dz)] = HAIR


def bun():
    """A curtain fringe parted in the middle and swept out to the temples, and a round bun high on the back of the head."""
    voxels = low_hair_cap()

    for x, bottom in zip(range(2, 10), CURTAIN_FRINGE_BOTTOMS):
        for z in range(bottom, SKULL_Z[-1] + 1):
            voxels[(x, SKULL_Y[-1] + 1, z)] = HAIR

    add_face_locks(voxels, CHEEK_LOCK_Z)

    for x in PONYTAIL_FULL:
        for z in (10, 11):
            voxels[(x, -1, z)] = BELT

    add_rounded_box(voxels, BUN_CORNER, BUN_SIZE)

    def is_strand(x, y, z):
        is_part = x in PONYTAIL_ROOT and y >= 7 and z >= SKULL_Z[-1]
        is_fringe_gap = y == SKULL_Y[-1] + 1 and x in (3, 8) and z <= 8

        return is_part or is_fringe_gap

    return head_attachment(shaded_hair(voxels, is_strand))


def bob():
    """Jaw-length hair over the ears with tips turned under, uneven bangs in clumps of two, a little shorter at the back."""
    voxels = low_hair_cap()
    head_cells = skull()

    def put(x, y, z):
        if (x, y, z) not in head_cells:
            voxels[(x, y, z)] = HAIR

    for x, bottom in zip(range(2, 10), BOB_BANG_BOTTOMS):
        for z in range(bottom, SKULL_Z[-1] + 1):
            voxels[(x, SKULL_Y[-1] + 1, z)] = HAIR

    for z in range(BOB_BOTTOM_Z, 9):
        is_tip = z == BOB_BOTTOM_Z

        for y in range(0, SKULL_Y[-1] + 1):
            put(0 if is_tip else -1, y, z)
            put(11 if is_tip else 12, y, z)
            put(0, y, z)
            put(11, y, z)

        is_back_trimmed = z == BOB_BOTTOM_Z

        for x in range(0, 12):
            if is_back_trimmed is False:
                put(x, -1, z)
                put(x, 0, z)

        put(SKULL_X[0], SKULL_Y[-1], z)
        put(SKULL_X[-1], SKULL_Y[-1], z)

    for x in range(0, 12):
        voxels.pop((x, 0, BOB_BOTTOM_Z), None)

    for x in range(1, 11):
        put(x, 0, BOB_BOTTOM_Z + 1)

    for side_x in (0, 11):
        for y in (8, 9):
            put(side_x, y, BOB_BOTTOM_Z - 1)

    def is_strand(x, y, z):
        is_bang_gap = y == SKULL_Y[-1] + 1 and x in (3, 5, 7) and z <= 8
        is_side_gap = x in (-1, 12) and y in (3, 6)
        is_back_gap = y == -1 and x in (3, 8)

        return is_bang_gap or (z <= 4 and (is_side_gap or is_back_gap))

    return head_attachment(shaded_hair(voxels, is_strand))


def add_hair_crest(voxels, x, y, width, depth, height, lean):
    for step in range(height):
        inset = step // 2
        left = x + lean * step

        for dx in range(inset, width - inset):
            for dy in range(inset, depth - inset):
                for z in range(10, 13 + step):
                    voxels[(left + dx, y + dy, z)] = HAIR


def messy_hair():
    voxels = {cell: color for cell, color in low_hair_cap().items() if is_above_ears(*cell)}

    for x, bottom in zip(range(2, 10), (8, 7, 8, 9, 7, 6, 8, 9)):
        for z in range(bottom, 11):
            voxels[(x, 10, z)] = HAIR

    add_face_locks(voxels, CHEEK_LOCK_Z)
    add_hair_crest(voxels, 1, 5, 4, 4, 2, -1)
    add_hair_crest(voxels, 7, 5, 4, 4, 1, 1)
    add_hair_crest(voxels, 4, 1, 4, 4, 3, 0)

    for side, dx in ((0, -1), (11, 1)):
        for y in (1, 2):
            for z in (7, 8):
                voxels[(side + dx, y, z)] = HAIR
                voxels[(side, y, z)] = HAIR

    shaded = shaded_hair(voxels, lambda x, y, z: y == 10 and x in (3, 6, 8) and z <= 8)

    return head_attachment(shaded)


def bright_face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((4, 15), (5, 14)):
        for z in (8, 9, 10, 11):
            put(left_x, z, IRIS)
            put(right_x, z, IRIS)

    put(5, 11, EYE_WHITE)
    put(14, 11, EYE_WHITE)

    for left_x, right_x in ((3, 16), (4, 15), (5, 14), (6, 13)):
        put(left_x, 12, LID)
        put(right_x, 12, LID)

    return voxels


def stern_face():
    voxels = {}

    def put(x, z, color):
        voxels[(x, 0, z)] = color

    for left_x, right_x in ((3, 16), (4, 15), (5, 14)):
        put(left_x, 10, IRIS)
        put(right_x, 10, IRIS)
        put(left_x, 11, LID)
        put(right_x, 11, LID)

    put(3, 10, EYE_WHITE)
    put(16, 10, EYE_WHITE)

    return voxels


def with_lashes(eyes):
    """Female eyes: the outer lid corner drops one row into a lash, or one column further out when the eye fills that row."""
    voxels = dict(eyes)
    lids = [cell for cell, color in eyes.items() if color == LID]
    middle = FACE_SIZE[0] / 2.0

    for outward in (-1, 1):
        side = [cell for cell in lids if (cell[0] - middle) * outward > 0]
        top = max(cell[2] for cell in side)
        corner_x = max((cell[0] for cell in side if cell[2] == top), key=lambda x: x * outward)
        lash = (corner_x, 0, top - 1)
        is_eye_below = lash in voxels

        if is_eye_below:
            voxels[(corner_x + outward, 0, top - 1)] = LID
        else:
            del voxels[(corner_x, 0, top)]
            voxels[lash] = LID

    return voxels


def stubble():
    """A thin jaw layer with joined moustache, uneven front cheeks, and sides rising toward the ears."""
    voxels = {}
    skin = doubled(skull())
    head_cells = head(MALE_BROWS)
    front_y = FACE_Y + 1
    side_tops = {12: 9, 13: 8, 14: 7, 15: 6, 16: 6, 17: 5, 18: 5, 19: 4}

    for x, y, z in skin:
        edge = min(x, 23 - x)
        top = 6 if edge <= 4 else 5 if edge <= 6 else 3 if edge <= 8 else 1
        cell = (x, front_y, z)

        if y == FACE_Y and z <= top and cell not in head_cells:
            voxels[cell] = HAIR_DARK

        if y not in side_tops or z > side_tops[y]:
            continue

        for dx, dy, dz in ((-1, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, -1)):
            cell = (x + dx, y + dy, z + dz)

            if cell not in head_cells and cell[1] < front_y:
                voxels[cell] = HAIR_DARK

    for x in range(8, 16):
        voxels[(x, front_y, 5)] = HAIR_DARK

    for x in range(9, 15):
        for z in (2, 3, 4):
            voxels.pop((x, front_y, z), None)

    for x in (7, 16):
        for z in range(2, 6):
            voxels[(x, front_y, z)] = HAIR_DARK

    left_tops = (5, 5, 3, 3, 4)
    right_tops = (4, 3, 3, 5, 5)

    for x, top in list(zip(range(2, 7), left_tops)) + list(zip(range(17, 22), right_tops)):
        for z in range(top + 1, 12):
            voxels.pop((x, front_y, z), None)

    return half_voxel_attachment(voxels)


def full_beard():
    voxels = {}
    head_cells = skull()
    side_tops = {5: 4, 6: 4, 7: 3, 8: 3, 9: 2}

    def put(x, y, z):
        if (x, y, z) not in head_cells:
            voxels[(x, y, z)] = HAIR

    for x, y, z in head_cells:
        if x < 1 or x > 10 or y not in side_tops or z > side_tops[y]:
            continue

        for dx, dy, dz in ((-1, 0, 0), (1, 0, 0), (0, 1, 0)):
            cell = (x + dx, y + dy, z + dz)
            is_mouth = cell[1] == 10 and cell[2] == 1 and 4 <= cell[0] <= 7

            if cell not in head_cells and is_mouth is False:
                put(*cell)

    lower_rows = {-1: (3, 8, 7, 10), -2: (4, 7, 8, 9)}

    for z, (left, right, back, front) in lower_rows.items():
        for x in range(left, right + 1):
            for y in range(back, front + 1):
                if x in (left, right) and y in (back, front):
                    continue

                put(x, y, z)

    for x, y, z in voxels:
        if x in (0, 11) or y <= 6 or (z <= 0 and x in (3, 8)):
            voxels[(x, y, z)] = HAIR_DARK

    return head_attachment(voxels)


def head_part(name, voxels):
    groups = all_in(GROUP_SKIN, voxels, (MOUTH, BROW))
    groups[BROW] = GROUP_HAIR

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=(HEAD_PIVOT[0] * 2, 0.0, HEAD_PIVOT[2] * 2),
                groups=groups)


def torso_part(name, voxels):
    """The pivot sits under the middle of the belt, so a bust or fuller hips do not shift the body."""
    belt = [(x, y) for x, y, z in voxels if z == TORSO_BELT]
    middle_x = (min(x for x, y in belt) + max(x for x, y in belt) + 1) / 2.0
    middle_depth = (min(y for x, y in belt) + max(y for x, y in belt) + 1) / 2.0
    pivot = (middle_x, 0.0, middle_depth)

    return Part(name, voxels, PIVOT_CUSTOM, pivot=pivot, groups=all_in(GROUP_CLOTHING, voxels, (BELT, BUCKLE)))


def hair_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, pivot=pivot, groups=all_in(GROUP_HAIR, voxels, (BELT,)))


def face_part(name, voxels):
    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=FACE_PIVOT,
                groups={IRIS: GROUP_EYES, BROW: GROUP_HAIR}, size=FACE_SIZE)


def stubble_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=pivot, groups=all_in(GROUP_HAIR, voxels))


def blush_part(name, drawn):
    voxels, pivot = drawn

    return Part(name, voxels, PIVOT_CUSTOM, detail=DETAIL_DOUBLE, pivot=pivot)


def parts():
    return [
        head_part("MaleHead", head(MALE_BROWS)),
        head_part("FemaleHead", head(FEMALE_BROWS)),
        torso_part("MaleTorso", male_torso()),
        torso_part("FemaleTorso", female_torso()),
        hair_part("HairShort", short_hair()),
        hair_part("HairLong", long_hair()),
        hair_part("HairPonytail", ponytail()),
        hair_part("HairBun", bun()),
        hair_part("HairBob", bob()),
        hair_part("HairMessy", messy_hair()),
        face_part("MaleEyesCalm", calm_face()),
        face_part("MaleEyesBright", bright_face()),
        face_part("MaleEyesStern", stern_face()),
        face_part("FemaleEyesCalm", with_lashes(calm_face())),
        face_part("FemaleEyesBright", with_lashes(bright_face())),
        face_part("FemaleEyesStern", with_lashes(stern_face())),
        blush_part("Blush", blush()),
        stubble_part("BeardStubble", stubble()),
        hair_part("BeardFull", full_beard()),
    ]
